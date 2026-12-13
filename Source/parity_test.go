package main

import (
	"encoding/json"
	"os"
	"path/filepath"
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
