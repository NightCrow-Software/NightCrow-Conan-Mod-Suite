package main

import (
	"bytes"
	"crypto/sha256"
	"encoding/json"
	"fmt"
	"image"
	_ "image/jpeg"
	_ "image/png"
	"io"
	"net/http"
	"net/url"
	"os"
	"path/filepath"
	"strings"
	"time"
)

type WorkshopInfo struct {
	ID      string `json:"publishedfileid"`
	Title   string `json:"title"`
	Preview string `json:"preview_url"`
	Updated int64  `json:"time_updated"`
	Result  int    `json:"result"`
	App     int    `json:"consumer_app_id"`
}
type Settings struct {
	LastProfile string `json:"last_profile"`
}

func infoLabel(m Mod, info map[string]WorkshopInfo) string {
	if t := strings.TrimSpace(info[m.ID].Title); t != "" {
		return strings.Join(strings.Fields(strings.ReplaceAll(t, "\x00", "")), " ")
	}
	return m.Pak
}
func workshopIDs(all []Installed, active []Mod) []string {
	seen := map[string]bool{}
	out := []string{}
	add := func(id string) {
		if validID(id) && !seen[id] {
			seen[id] = true
			out = append(out, id)
		}
	}
	for _, m := range all {
		add(m.ID)
	}
	for _, m := range active {
		add(m.ID)
	}
	return out
}
func fetchWorkshop(client *http.Client, endpoint string, ids []string) (map[string]WorkshopInfo, error) {
	out := map[string]WorkshopInfo{}
	for _, id := range ids {
		if !validID(id) {
			return out, fmt.Errorf("Ungültige ID")
		}
	}
	secure := *client
	secure.CheckRedirect = func(*http.Request, []*http.Request) error { return http.ErrUseLastResponse }
	client = &secure
	for start := 0; start < len(ids); start += 50 {
		end := start + 50
		if end > len(ids) {
			end = len(ids)
		}
		form := url.Values{}
		form.Set("itemcount", fmt.Sprint(end-start))
		allowed := map[string]bool{}
		for i, id := range ids[start:end] {
			form.Set(fmt.Sprintf("publishedfileids[%d]", i), id)
			allowed[id] = true
		}
		resp, e := client.PostForm(endpoint, form)
		if e != nil {
			return out, e
		}
		var result struct {
			Response struct {
				Items []WorkshopInfo `json:"publishedfiledetails"`
			} `json:"response"`
		}
		if resp.StatusCode != 200 {
			resp.Body.Close()
			return out, fmt.Errorf("Steam HTTP %d", resp.StatusCode)
		}
		data, readErr := io.ReadAll(io.LimitReader(resp.Body, (16<<20)+1))
		if readErr != nil {
			e = readErr
		} else if len(data) > 16<<20 {
			e = fmt.Errorf("Antwort zu groß")
		} else {
			e = json.Unmarshal(data, &result)
		}
		resp.Body.Close()
		if e != nil {
			return out, e
		}
		if result.Response.Items == nil {
			return out, fmt.Errorf("Antwortstruktur fehlt")
		}
		for _, m := range result.Response.Items {
			if allowed[m.ID] && m.Result == 1 && m.App == 440900 && strings.TrimSpace(m.Title) != "" {
				out[m.ID] = m
			}
		}
	}
	return out, nil
}
func previewAllowed(raw string) bool {
	u, e := url.Parse(raw)
	if e != nil || u.Scheme != "https" || u.User != nil || u.Port() != "" {
		return false
	}
	h := strings.ToLower(u.Hostname())
	return h == "steamuserimages-a.akamaihd.net" || h == "steamusercontent-a.akamaihd.net" || h == "images.steamusercontent.com" || strings.HasSuffix(h, ".steamusercontent.com") || strings.HasSuffix(h, ".steamstatic.com")
}
func previewClient() *http.Client {
	return &http.Client{Timeout: 12 * time.Second, CheckRedirect: func(r *http.Request, via []*http.Request) error {
		if len(via) > 4 || !previewAllowed(r.URL.String()) {
			return fmt.Errorf("Vorschau-Weiterleitung blockiert")
		}
		return nil
	}}
}
func checkedImage(b []byte) (image.Image, error) {
	if len(b) > 12<<20 {
		return nil, fmt.Errorf("Bild zu groß")
	}
	c, _, e := image.DecodeConfig(bytes.NewReader(b))
	if e != nil {
		return nil, e
	}
	if c.Width <= 0 || c.Height <= 0 || int64(c.Width)*int64(c.Height) > 20000000 {
		return nil, fmt.Errorf("Bildauflösung zu groß")
	}
	im, _, e := image.Decode(bytes.NewReader(b))
	return im, e
}
func readImage(p string) (image.Image, error) {
	f, e := os.Open(p)
	if e != nil {
		return nil, e
	}
	defer f.Close()
	b, e := io.ReadAll(io.LimitReader(f, 12<<20+1))
	if e != nil {
		return nil, e
	}
	return checkedImage(b)
}
func fetchPreview(raw, path string) error {
	if !previewAllowed(raw) {
		return fmt.Errorf("Unbekannte Bildadresse")
	}
	r, e := previewClient().Get(raw)
	if e != nil {
		return e
	}
	defer r.Body.Close()
	if r.StatusCode != 200 {
		return fmt.Errorf("Bild HTTP %d", r.StatusCode)
	}
	b, e := io.ReadAll(io.LimitReader(r.Body, 12<<20+1))
	if e != nil {
		return e
	}
	if _, e = checkedImage(b); e != nil {
		return e
	}
	return atomicWrite(path, b)
}
func profileImagePath(home, name string) string {
	return filepath.Join(home, "ProfileImages", fmt.Sprintf("%x.img", sha256.Sum256([]byte(strings.ToLower(strings.TrimSpace(name))))))
}
func moveMod(ms []Mod, from, to int) bool {
	if from < 0 || to < 0 || from >= len(ms) || to >= len(ms) || from == to {
		return false
	}
	m := ms[from]
	if from < to {
		copy(ms[from:to], ms[from+1:to+1])
	} else {
		copy(ms[to+1:from+1], ms[to:from])
	}
	ms[to] = m
	return true
}
func saveJSON(path string, v any) error {
	b, e := json.MarshalIndent(v, "", "  ")
	if e != nil {
		return e
	}
	return atomicWrite(path, b)
}

func workshopError(e error) string {
	if t, ok := e.(interface{ Timeout() bool }); ok && t.Timeout() {
		return "Zeitüberschreitung"
	}
	if strings.HasPrefix(e.Error(), "Steam HTTP ") {
		return e.Error()
	}
	return "Steam-Abruf unvollständig"
}
func previewPath(home, id string, w WorkshopInfo) string {
	legacy := filepath.Join(home, "WorkshopPreviews", id+".img")
	if w.Preview == "" {
		return legacy
	}
	return filepath.Join(home, "WorkshopPreviews", fmt.Sprintf("%s-%x.img", id, sha256.Sum256([]byte(fmt.Sprint(w.Updated, "|", w.Preview)))))
}
