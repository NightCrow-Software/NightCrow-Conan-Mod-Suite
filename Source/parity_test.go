package main

import (
	"encoding/json"
	"os"
	"path/filepath"
	"reflect"
	"strings"
	"testing"
)

// Das .NET-Testprogramm stellt nur synthetische Eingaben bereit.
func TestParity(t *testing.T) {
	dir := os.Getenv("NC_PARITY_DIR")
	if dir == "" {
		t.Skip("Nur über Compare.ps1")
	}
	var cases []json.RawMessage
	data, e := os.ReadFile(filepath.Join(dir, "cases.json"))
	if e != nil {
		t.Fatal(e)
	}
	if e = json.Unmarshal(data, &cases); e != nil {
		t.Fatal(e)
	}
	results := []any{}
	for _, raw := range cases {
		r, g, _ := fixture(t)
		p := filepath.Join(r, "Profiles.json")
		put(t, p, raw)
		store, e := loadStore(p)
		if e != nil {
			results = append(results, "invalid")
			continue
		}
		if len(store.Profiles) == 0 {
			results = append(results, "empty")
			continue
		}
		put(t, filepath.Join(r, "steamapps/workshop/content/440900/123456/Zwei.pak"), []byte("x"))
		put(t, filepath.Join(g, "ConanSandbox/Mods/Ö.pak"), []byte("x"))
		a := scan([]string{r}, g)
		ms := store.Profiles[0].Mods
		if len(ms) > 1 {
			moveMod(ms, 0, len(ms)-1)
		}
		if _, e = applyList(g, filepath.Join(r, "Backups"), ms, a); e != nil {
			results = append(results, "blocked")
			continue
		}
		content, e := os.ReadFile(filepath.Join(g, "ConanSandbox/Mods/modlist.txt"))
		if e != nil {
			t.Fatal(e)
		}
		results = append(results, strings.ReplaceAll(filepath.ToSlash(string(content)), filepath.ToSlash(r), "$ROOT"))
	}
	b, e := json.Marshal(results)
	if e != nil {
		t.Fatal(e)
	}
	f, e := os.OpenFile(filepath.Join(dir, "go.json"), os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0600)
	if e != nil {
		t.Fatal(e)
	}
	defer f.Close()
	if _, e = f.Write(b); e != nil {
		t.Fatal(e)
	}
}

func TestReadBack(t *testing.T) {
	dir := os.Getenv("NC_PARITY_DIR")
	if dir == "" {
		t.Skip("Nur über Compare.ps1")
	}
	read := func(name string) []json.RawMessage {
		b, e := os.ReadFile(filepath.Join(dir, name))
		if e != nil {
			t.Fatal(e)
		}
		var result []json.RawMessage
		if e = json.Unmarshal(b, &result); e != nil {
			t.Fatal(e)
		}
		return result
	}
	input, output := read("cases.json"), read("roundtrip.json")
	if len(input) != len(output) {
		t.Fatal("Fallzahl")
	}
	r := t.TempDir()
	n := 0
	for i, raw := range input {
		p := filepath.Join(r, "v1.json")
		put(t, p, raw)
		original, e := loadStore(p)
		if e != nil {
			if string(output[i]) != "null" {
				t.Fatal("Ungültiges Profil übernommen", i)
			}
			continue
		}
		put(t, p, output[i])
		actual, e := loadStore(p)
		if e != nil || !reflect.DeepEqual(original, actual) {
			t.Fatal("Rücklesefehler", i, e)
		}
		n++
	}
	if n == 0 {
		t.Fatal("Kein gültiges Profil")
	}
	source, err := loadStore(filepath.Join(dir, "go-v1.json"))
	if err != nil {
		t.Fatal(err)
	}
	exported, err := loadStore(filepath.Join(dir, "f04.json"))
	if err != nil || !reflect.DeepEqual(source, exported) {
		t.Fatal("F04-Export weicht ab", err)
	}
	t.Log("F04-Export aller vier Profile identisch")
	t.Logf("%d gültige Stores in Go identisch zurückgelesen", n)
}

// Die Abnahmedatei wird mit der unveränderten Go-Speicherfunktion erzeugt.
func TestOrderFixture(t *testing.T) {
	dir := os.Getenv("NC_PARITY_DIR")
	if dir == "" {
		t.Skip("Nur über Compare.ps1")
	}
	s, e := loadStore(filepath.Join(dir, "acceptance.json"))
	if e != nil {
		t.Fatal(e)
	}
	if len(s.Profiles) != 4 {
		t.Fatal("Profilzahl")
	}
	for i, n := range []int{5, 5, 0, 74} {
		if len(s.Profiles[i].Mods) != n {
			t.Fatal("Zeilenzahl", i)
		}
	}
	target := filepath.Join(dir, "go-v1.json")
	if _, e := os.Lstat(target); !os.IsNotExist(e) {
		t.Fatal("Ziel existiert")
	}
	if e = saveStore(target, s); e != nil {
		t.Fatal(e)
	}
	loaded, e := loadStore(target)
	if e != nil || !reflect.DeepEqual(s, loaded) {
		t.Fatal("Go-Reihenfolge verändert")
	}
}
