package main

import (
	"errors"
	"fmt"
	"net/http"
	"net/http/httptest"
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

func TestLibraries(t *testing.T) {
	r, g, _ := fixture(t)
	q := t.TempDir()
	put(t, filepath.Join(q, "steamapps/workshop/content/440900/123456/First.pak"), []byte("other"))
	a := scan([]string{r, q, r}, g)
	if len(a) != 3 {
		t.Errorf("Treffer %d", len(a))
	}
	if _, e := resolve(Mod{ID: "123456", Pak: "First.pak"}, a); e == nil {
		t.Error("mehrdeutig")
	}
	if _, e := resolve(Mod{ID: "123456", Pak: "old/First.pak"}, scan([]string{r}, g)); e == nil {
		t.Error("Ersatzpfad")
	}
}
func TestInvalidStore(t *testing.T) {
	p := filepath.Join(t.TempDir(), "Profiles.json")
	for i, s := range []string{"null", "{}", `{"version":1,"profiles":null}`, `{"profiles":[]}`, `{"version":1,"profiles":[{"name":"X"}]}`, `{"version":1,"profiles":[{"name":"X","mods":[{"pak":"A.pak","local":true},{"pak":"a.pak","local":true}]}]}`, `{"version":1,"profiles":[],"future":1}`, `{"version":1,"profiles":[],"profiles":[]}`} {
		put(t, p, []byte(s))
		if _, e := loadStore(p); e == nil {
			t.Errorf("Fall %d", i)
		}
	}
}
func TestRoundtripRestore(t *testing.T) {
	r, g, a := fixture(t)
	p := filepath.Join(g, "ConanSandbox", "Mods", "modlist.txt")
	backup := filepath.Join(r, "Backups")
	put(t, filepath.Join(filepath.Dir(a[0].Path), "Zwei.pak"), []byte("b"))
	put(t, filepath.Join(filepath.Dir(p), "Ö.pak"), []byte("x"))
	a = scan([]string{r}, g)
	ms := []Mod{{ID: "123456", Pak: "Zwei.pak"}, {ID: "123456", Pak: "First.pak"}, {Local: true, Pak: "Ö.pak"}}
	store := filepath.Join(r, "Profiles.json")
	if e := saveStore(store, Store{1, []Profile{{"Über", ms}}}); e != nil {
		t.Fatal(e)
	}
	s, e := loadStore(store)
	if e != nil || fmt.Sprint(s.Profiles[0].Mods) != fmt.Sprint(ms) {
		t.Fatal(e)
	}
	if _, e = applyList(g, backup, ms, a); e != nil {
		t.Fatal(e)
	}
	old, _ := os.ReadFile(p)
	if _, e = applyList(g, backup, append(ms, ms[0]), a); e == nil {
		t.Error("Duplikat")
	}
	put(t, filepath.Join(r, "locked"), []byte("x"))
	if _, e = applyList(g, filepath.Join(r, "locked"), nil, a); e == nil {
		t.Fatal("Backupfehler")
	}
	b, e := applyList(g, backup, nil, a)
	if e != nil {
		t.Fatal(e)
	}
	txt, e := readText(b)
	if e != nil || txt != string(old) {
		t.Fatal("Backup")
	}
	restored, e := importList(txt, a)
	if e != nil {
		t.Fatal(e)
	}
	if _, e = applyList(g, backup, restored, a); e != nil {
		t.Fatal(e)
	}
	data, _ := os.ReadFile(p)
	if string(data) != string(old) {
		t.Fatal("Restore")
	}
}
func TestWorkshopContract(t *testing.T) {
	ids := workshopIDs(nil, []Mod{{ID: "0"}, {ID: "012"}, {ID: "18446744073709551616"}, {ID: "12"}})
	if strings.Join(ids, ",") != "12" {
		t.Error("ungültige IDs")
	}
	for _, code := range []int{403, 429, 503} {
		calls := 0
		s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			calls++
			if calls > 1 {
				w.WriteHeader(code)
				return
			}
			fmt.Fprint(w, `{"response":{"publishedfiledetails":[{"publishedfileid":"1","result":1,"title":"A","consumer_app_id":440900},{"publishedfileid":"2","result":1,"title":"B"}]}}`)
		}))
		var batch []string
		for i := 1; i <= 51; i++ {
			batch = append(batch, fmt.Sprint(i))
		}
		m, e := fetchWorkshop(s.Client(), s.URL, batch)
		s.Close()
		if e == nil || len(m) != 1 || m["1"].Title != "A" || calls != 2 {
			t.Error(code)
		}
	}
}
func TestGuard(t *testing.T) {
	r, g, a := fixture(t)
	p := filepath.Join(g, "ConanSandbox", "Mods", "modlist.txt")
	put(t, p, []byte("original"))
	for _, stop := range []int{1, 2} {
		calls := 0
		_, e := applyGuarded(g, filepath.Join(r, "Backups"), []Mod{a[0].Mod}, a, func() error {
			calls++
			if calls == stop {
				return errors.New("läuft oder unbekannt")
			}
			return nil
		})
		b, _ := os.ReadFile(p)
		if e == nil || calls != stop || string(b) != "original" {
			t.Fatal(stop)
		}
	}
}
func TestWorkshopOffline(t *testing.T) {
	s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) { fmt.Fprint(w, "{}") }))
	defer s.Close()
	if _, e := fetchWorkshop(s.Client(), s.URL, []string{"1"}); e == nil {
		t.Error("fehlende Antwortstruktur")
	}
	if previewAllowed("https://images.steamusercontent.com:123/x") {
		t.Error("Port")
	}
}

func TestPublicWorkshop(t *testing.T) {
	if os.Getenv("NC_PUBLIC_WORKSHOP_TEST") != "1" {
		t.Skip("Nur mit Freigabe")
	}
	m, e := fetchWorkshop(&http.Client{Timeout: 15 * time.Second}, "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/", []string{"880454836"})
	if e != nil || len(m) != 1 {
		t.Fatal("Abruf fehlgeschlagen", e)
	}
	info := m["880454836"]
	if info.Title == "" || info.App != 440900 || !previewAllowed(info.Preview) {
		t.Fatal("Felder")
	}
	p := filepath.Join(t.TempDir(), "probe.img")
	if e = fetchPreview(info.Preview, p); e != nil {
		t.Fatal(e)
	}
}
func TestLockedAndEmpty(t *testing.T) {
	r, g, a := fixture(t)
	p := filepath.Join(g, "ConanSandbox", "Mods", "modlist.txt")
	put(t, p, []byte("original"))
	lock := filepath.Join(g, "ConanSandbox", ".nightcrow-apply.lock")
	put(t, lock, nil)
	if _, e := applyList(g, r, nil, a); e == nil {
		t.Error("Sperre")
	}
	os.Remove(lock)
	put(t, a[0].Path, nil)
	if _, e := applyList(g, r, []Mod{a[0].Mod}, a); e == nil {
		t.Error("Leere PAK")
	}
	b, _ := os.ReadFile(p)
	if string(b) != "original" {
		t.Fatal("Original verändert")
	}
}
