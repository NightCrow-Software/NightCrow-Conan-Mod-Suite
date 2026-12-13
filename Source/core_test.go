package main

import (
	"os"
	"path/filepath"
	"strings"
	"testing"
)

func put(t *testing.T, p string, b []byte) {
	t.Helper()
	if e := os.MkdirAll(filepath.Dir(p), 0755); e != nil {
		t.Fatal(e)
	}
	if e := os.WriteFile(p, b, 0644); e != nil {
		t.Fatal(e)
	}
}
func fixture(t *testing.T) (string, string, []Installed) {
	t.Helper()
	r := t.TempDir()
	game := filepath.Join(r, "steamapps", "common", "Conan Exiles")
	if e := os.MkdirAll(filepath.Join(game, "ConanSandbox", "Binaries", "Win64"), 0755); e != nil {
		t.Fatal(e)
	}
	put(t, filepath.Join(r, "steamapps", "workshop", "content", "440900", "123456", "First.pak"), []byte("first"))
	put(t, filepath.Join(r, "steamapps", "workshop", "content", "440900", "987654", "Second.pak"), []byte("second"))
	return r, game, scan([]string{r}, game)
}
func TestPortable(t *testing.T) {
	r, g, a := fixture(t)
	_, g2, a2 := fixture(t)
	if len(a) != 2 || len(a2) != 2 {
		t.Fatal(a, a2)
	}
	mods, e := importList("*D:\\SteamLibrary\\steamapps\\workshop\\content\\440900\\987654\\Second.pak\r\n*123456/First.pak\r\n", a)
	if e != nil {
		t.Fatal(e)
	}
	s := Store{1, []Profile{{"Duo", mods}}}
	p := filepath.Join(r, "Profiles.json")
	if e = saveStore(p, s); e != nil {
		t.Fatal(e)
	}
	s, e = loadStore(p)
	if e != nil {
		t.Fatal(e)
	}
	b, e := applyList(g2, filepath.Join(g2, "Backups"), s.Profiles[0].Mods, a2)
	if e != nil || b != "" {
		t.Fatal(b, e)
	}
	text, e := readText(filepath.Join(g2, "ConanSandbox", "Mods", "modlist.txt"))
	if e != nil || !strings.HasPrefix(text, "*"+a2[1].Path) || strings.Contains(text, g) {
		t.Fatal(text, e)
	}
	if !strings.Contains(text, "\r\n*"+a2[0].Path) {
		t.Fatal(text)
	}
}
func TestBackupAndMissing(t *testing.T) {
	r, g, a := fixture(t)
	p := filepath.Join(g, "ConanSandbox", "Mods", "modlist.txt")
	put(t, p, []byte("original"))
	if _, e := applyList(g, filepath.Join(r, "backup"), []Mod{{ID: "111", Pak: "Missing.pak"}}, a); e == nil {
		t.Fatal("missing accepted")
	}
	b, _ := os.ReadFile(p)
	if string(b) != "original" {
		t.Fatal(string(b))
	}
	bak, e := applyList(g, filepath.Join(r, "backup"), nil, a)
	if e != nil {
		t.Fatal(e)
	}
	b, _ = os.ReadFile(bak)
	if string(b) != "original" {
		t.Fatal(string(b))
	}
	b, _ = os.ReadFile(p)
	if len(b) != 0 {
		t.Fatal(b)
	}
}
func TestRejectInvalid(t *testing.T) {
	for _, s := range []string{"*123/a.pak\n*123/a.pak", "*123/../a.pak", "hello"} {
		if _, e := importList(s, nil); e == nil {
			t.Fatal(s)
		}
	}
}
func TestDiscovery(t *testing.T) {
	r, g, _ := fixture(t)
	put(t, filepath.Join(r, "steamapps", "appmanifest_440900.acf"), []byte(`"installdir" "Conan Exiles"`))
	if gs := findGames([]string{r}); len(gs) != 1 || gs[0] != g {
		t.Fatal(gs)
	}
}
func TestAmbiguous(t *testing.T) {
	a := []Installed{{Mod: Mod{ID: "123", Pak: "A.pak"}, Path: "C:/one/A.pak"}, {Mod: Mod{ID: "456", Pak: "A.pak"}, Path: "D:/two/A.pak"}}
	if _, e := importList("A.pak", a); e == nil {
		t.Fatal("ambiguity accepted")
	}
	m, e := importList("*D:/two/A.pak", a)
	if e != nil || m[0].ID != "456" {
		t.Fatal(m, e)
	}
}
