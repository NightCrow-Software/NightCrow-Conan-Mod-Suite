package main

import (
	"bytes"
	"image"
	"image/png"
	"net/http"
	"net/http/httptest"
	"path/filepath"
	"strings"
	"testing"
)

func TestWorkshopMetadata(t *testing.T) {
	s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if r.Method != "POST" || r.ParseForm() != nil || r.Form.Get("itemcount") != "2" || r.Form.Get("publishedfileids[0]") != "123" {
			t.Error("bad form")
		}
		w.Write([]byte(`{"response":{"publishedfiledetails":[{"publishedfileid":"123","title":"A mod","result":1,"consumer_app_id":440900},{"publishedfileid":"456","result":9},{"publishedfileid":"999","result":1,"title":"unexpected"}]}}`))
	}))
	defer s.Close()
	m, e := fetchWorkshop(s.Client(), s.URL, []string{"123", "456"})
	if e != nil || len(m) != 1 || infoLabel(Mod{ID: "123", Pak: "a.pak"}, m) != "A mod" || infoLabel(Mod{ID: "456", Pak: "b.pak"}, m) != "b.pak" {
		t.Fatal(m, e)
	}
}
func TestWorkshopError(t *testing.T) {
	s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) { w.WriteHeader(503) }))
	defer s.Close()
	if _, e := fetchWorkshop(s.Client(), s.URL, []string{"123"}); e == nil {
		t.Fatal("503 accepted")
	}
}
func TestMoveOrder(t *testing.T) {
	ms := []Mod{{ID: "1"}, {ID: "2"}, {ID: "3"}, {ID: "4"}}
	if !moveMod(ms, 0, 3) || ms[3].ID != "1" || ms[0].ID != "2" || !moveMod(ms, 3, 1) || ms[1].ID != "1" || moveMod(ms, 0, 4) {
		t.Fatal(ms)
	}
}
func TestProfilePicture(t *testing.T) {
	p := profileImagePath("root", "../Duo")
	if filepath.Dir(p) != filepath.Join("root", "ProfileImages") || p != profileImagePath("root", "../DUO") {
		t.Fatal(p)
	}
	var b bytes.Buffer
	png.Encode(&b, image.NewRGBA(image.Rect(0, 0, 4, 4)))
	im, e := checkedImage(b.Bytes())
	if e != nil || im.Bounds().Dx() != 4 {
		t.Fatal(e)
	}
	if _, e = checkedImage([]byte("bad")); e == nil {
		t.Fatal("bad accepted")
	}
}
func TestPreviewURLs(t *testing.T) {
	for _, s := range []string{"http://steamusercontent.com/a", "https://steamstatic.com.evil.example/a", "https://localhost/a", "https://user@images.steamusercontent.com/a"} {
		if previewAllowed(s) {
			t.Fatal(s)
		}
	}
	if !previewAllowed("https://steamuserimages-a.akamaihd.net/ugc/a") {
		t.Fatal("valid blocked")
	}
}
func TestSettingsAndIDs(t *testing.T) {
	a := []Installed{{Mod: Mod{ID: "123"}}, {Mod: Mod{ID: "123"}}}
	ids := workshopIDs(a, []Mod{{ID: "456"}, {ID: "bad"}})
	if strings.Join(ids, ",") != "123,456" {
		t.Fatal(ids)
	}
	p := filepath.Join(t.TempDir(), "LauncherSettings.json")
	if e := saveJSON(p, Settings{LastProfile: "Duo"}); e != nil {
		t.Fatal(e)
	}
}
