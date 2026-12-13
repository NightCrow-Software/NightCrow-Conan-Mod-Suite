package main

import (
	"encoding/binary"
	"encoding/json"
	"fmt"
	"os"
	"path/filepath"
	"regexp"
	"sort"
	"strings"
	"time"
	"unicode/utf16"
)

type Mod struct {
	ID    string `json:"workshop_id,omitempty"`
	Pak   string `json:"pak"`
	Local bool   `json:"local,omitempty"`
}
type Profile struct {
	Name string `json:"name"`
	Mods []Mod  `json:"mods"`
}
type Store struct {
	Version  int       `json:"version"`
	Profiles []Profile `json:"profiles"`
}
type Installed struct {
	Mod
	Path string
}

var numeric = regexp.MustCompile(`^[0-9]+$`)
var vdfPath = regexp.MustCompile(`(?i)"path"\s*"((?:\\.|[^"\\])*)"`)
var vdfInstall = regexp.MustCompile(`(?i)"installdir"\s*"((?:\\.|[^"\\])*)"`)

func norm(s string) string { return strings.ToLower(strings.ReplaceAll(s, `\`, "/")) }
func equal(a, b Mod) bool  { return a.ID == b.ID && a.Local == b.Local && norm(a.Pak) == norm(b.Pak) }
func validPak(s string) bool {
	if s == "" || strings.ContainsAny(s, "\r\n\x00:") || !strings.HasSuffix(strings.ToLower(s), ".pak") {
		return false
	}
	for _, p := range strings.Split(strings.ReplaceAll(s, `\`, "/"), "/") {
		if p == "" || p == "." || p == ".." {
			return false
		}
	}
	return true
}
func readText(path string) (string, error) {
	b, e := os.ReadFile(path)
	if e != nil {
		return "", e
	}
	if len(b) >= 2 && ((b[0] == 255 && b[1] == 254) || (b[0] == 254 && b[1] == 255)) {
		var bo binary.ByteOrder = binary.LittleEndian
		if b[0] == 254 {
			bo = binary.BigEndian
		}
		if len(b)%2 != 0 {
			return "", fmt.Errorf("Ungültige UTF-16-Datei")
		}
		u := make([]uint16, (len(b)-2)/2)
		for i := range u {
			u[i] = bo.Uint16(b[2+i*2:])
		}
		return string(utf16.Decode(u)), nil
	}
	return strings.TrimPrefix(string(b), "\ufeff"), nil
}
func importList(s string, installed []Installed) ([]Mod, error) {
	out := []Mod{}
	for n, line := range strings.Split(s, "\n") {
		line = strings.TrimSpace(line)
		if line == "" || strings.HasPrefix(line, "#") || strings.HasPrefix(line, "//") {
			continue
		}
		line = strings.TrimSpace(strings.TrimPrefix(line, "*"))
		line = strings.Trim(line, "\"")
		p := strings.Split(strings.ReplaceAll(line, `\`, "/"), "/")
		if !strings.HasSuffix(strings.ToLower(line), ".pak") {
			return nil, fmt.Errorf("Zeile %d: keine .pak-Datei", n+1)
		}
		m := Mod{Pak: p[len(p)-1]}
		for i := 0; i < len(p)-1; i++ {
			if numeric.MatchString(p[i]) && (i == 0 || (i >= 2 && strings.EqualFold(p[i-2], "content") && p[i-1] == "440900") || (i >= 1 && strings.EqualFold(p[i-1], "Mods"))) {
				m.ID = p[i]
				m.Pak = strings.Join(p[i+1:], "/")
				break
			}
		}
		if m.ID == "" {
			matches := []Installed{}
			for _, a := range installed {
				if strings.EqualFold(norm(a.Path), norm(line)) {
					matches = append(matches, a)
				}
			}
			if len(matches) == 0 {
				for _, a := range installed {
					if strings.EqualFold(filepath.Base(a.Pak), m.Pak) {
						matches = append(matches, a)
					}
				}
			}
			if len(matches) == 1 {
				m = matches[0].Mod
			} else if len(matches) > 1 {
				return nil, fmt.Errorf("Zeile %d: %s ist mehrdeutig. Bitte Workshop-ID angeben.", n+1, m.Pak)
			} else {
				m.Local = true
			}
		}
		if !validPak(m.Pak) {
			return nil, fmt.Errorf("Zeile %d: ungültiger Dateiname", n+1)
		}
		for _, a := range out {
			if equal(a, m) {
				return nil, fmt.Errorf("Zeile %d: doppelte Mod", n+1)
			}
		}
		out = append(out, m)
	}
	return out, nil
}
func resolve(m Mod, all []Installed) (string, error) {
	matches := []Installed{}
	for _, a := range all {
		if equal(m, a.Mod) {
			matches = append(matches, a)
		}
	}
	if len(matches) == 0 && m.ID != "" {
		for _, a := range all {
			if a.ID == m.ID && strings.EqualFold(filepath.Base(a.Pak), filepath.Base(m.Pak)) {
				matches = append(matches, a)
			}
		}
	}
	if len(matches) == 0 {
		return "", fmt.Errorf("Fehlt: %s (%s)", m.Pak, m.ID)
	}
	if len(matches) > 1 {
		return "", fmt.Errorf("Mehrdeutig: %s", m.Pak)
	}
	if st, e := os.Stat(matches[0].Path); e != nil || st.IsDir() || st.Size() == 0 {
		return "", fmt.Errorf("Nicht lesbar oder leer: %s", m.Pak)
	}
	return matches[0].Path, nil
}
func libraryPaths(roots []string) []string {
	out := []string{}
	seen := map[string]bool{}
	add := func(p string) {
		p = filepath.Clean(p)
		if p != "." && !seen[norm(p)] {
			seen[norm(p)] = true
			out = append(out, p)
		}
	}
	for _, r := range roots {
		if r == "" {
			continue
		}
		add(r)
		b, e := os.ReadFile(filepath.Join(r, "steamapps", "libraryfolders.vdf"))
		if e == nil {
			for _, m := range vdfPath.FindAllStringSubmatch(string(b), -1) {
				add(strings.ReplaceAll(m[1], `\\`, `\`))
			}
		}
	}
	return out
}
func isGame(p string) bool {
	for _, rel := range []string{"ConanSandbox/Binaries/Win64", "ConanSandbox/Content"} {
		if s, e := os.Stat(filepath.Join(p, filepath.FromSlash(rel))); e == nil && s.IsDir() {
			return true
		}
	}
	return false
}
func findGames(libs []string) []string {
	out := []string{}
	seen := map[string]bool{}
	for _, r := range libs {
		base := filepath.Join(r, "steamapps", "common")
		p := filepath.Join(base, "Conan Exiles")
		if b, e := os.ReadFile(filepath.Join(r, "steamapps", "appmanifest_440900.acf")); e == nil {
			if m := vdfInstall.FindStringSubmatch(string(b)); len(m) > 1 {
				p = filepath.Join(base, m[1])
			}
		}
		if isGame(p) && !seen[norm(p)] {
			out = append(out, p)
			seen[norm(p)] = true
		}
	}
	return out
}
func scan(libs []string, game string) []Installed {
	out := []Installed{}
	seen := map[string]bool{}
	add := func(root, id string, local bool) {
		filepath.WalkDir(root, func(p string, d os.DirEntry, e error) error {
			if e != nil {
				return nil
			}
			if d.IsDir() {
				return nil
			}
			if !strings.HasSuffix(strings.ToLower(p), ".pak") {
				return nil
			}
			rel, e := filepath.Rel(root, p)
			if e != nil || !validPak(filepath.ToSlash(rel)) {
				return nil
			}
			m := Mod{ID: id, Pak: filepath.ToSlash(rel), Local: local}
			k := id + "|" + norm(m.Pak)
			if local {
				k = "local|" + norm(m.Pak)
			}
			if !seen[k] {
				seen[k] = true
				out = append(out, Installed{m, p})
			}
			return nil
		})
	}
	for _, r := range libs {
		w := filepath.Join(r, "steamapps", "workshop", "content", "440900")
		ds, _ := os.ReadDir(w)
		for _, d := range ds {
			if d.IsDir() && numeric.MatchString(d.Name()) {
				add(filepath.Join(w, d.Name()), d.Name(), false)
			}
		}
	}
	if game != "" {
		add(filepath.Join(game, "ConanSandbox", "Mods"), "", true)
	}
	sort.Slice(out, func(i, j int) bool { return norm(out[i].Pak) < norm(out[j].Pak) })
	return out
}
func atomicWrite(p string, b []byte) error {
	if e := os.MkdirAll(filepath.Dir(p), 0755); e != nil {
		return e
	}
	f, e := os.CreateTemp(filepath.Dir(p), ".nightcrow-*")
	if e != nil {
		return e
	}
	tmp := f.Name()
	defer os.Remove(tmp)
	if _, e = f.Write(b); e != nil {
		f.Close()
		return e
	}
	if e = f.Sync(); e != nil {
		f.Close()
		return e
	}
	if e = f.Close(); e != nil {
		return e
	}
	return os.Rename(tmp, p)
}
func loadStore(p string) (Store, error) {
	s := Store{Version: 1, Profiles: []Profile{}}
	b, e := os.ReadFile(p)
	if os.IsNotExist(e) {
		return s, nil
	}
	if e != nil {
		return s, e
	}
	if e = json.Unmarshal(b, &s); e != nil {
		return s, e
	}
	if s.Version != 1 {
		return s, fmt.Errorf("Unbekannte Profilversion")
	}
	names := map[string]bool{}
	for _, pr := range s.Profiles {
		k := strings.ToLower(strings.TrimSpace(pr.Name))
		if k == "" || names[k] {
			return s, fmt.Errorf("Ungültiger Profilname")
		}
		names[k] = true
		for _, m := range pr.Mods {
			if !validPak(m.Pak) || (m.ID != "" && !numeric.MatchString(m.ID)) || (m.ID == "" && !m.Local) || (m.ID != "" && m.Local) {
				return s, fmt.Errorf("Ungültiger Profileintrag")
			}
		}
	}
	return s, nil
}
func saveStore(p string, s Store) error {
	b, e := json.MarshalIndent(s, "", "  ")
	if e != nil {
		return e
	}
	return atomicWrite(p, b)
}
func applyList(game, backup string, mods []Mod, all []Installed) (string, error) {
	if !isGame(game) {
		return "", fmt.Errorf("Conan-Installation nicht gefunden")
	}
	lines := []string{}
	for _, m := range mods {
		p, e := resolve(m, all)
		if e != nil {
			return "", e
		}
		if strings.ContainsAny(p, "\r\n") {
			return "", fmt.Errorf("Ungültiger Pfad")
		}
		lines = append(lines, "*"+p)
	}
	target := filepath.Join(game, "ConanSandbox", "Mods", "modlist.txt")
	old, e := os.ReadFile(target)
	saved := ""
	if e == nil {
		saved = filepath.Join(backup, "modlist-"+time.Now().Format("20060102-150405.000000000")+".txt")
		if e = atomicWrite(saved, old); e != nil {
			return "", fmt.Errorf("Backup fehlgeschlagen: %w", e)
		}
	} else if !os.IsNotExist(e) {
		return "", e
	}
	content := strings.Join(lines, "\r\n")
	if len(lines) > 0 {
		content += "\r\n"
	}
	if e = atomicWrite(target, []byte(content)); e != nil {
		return saved, e
	}
	return saved, nil
}
