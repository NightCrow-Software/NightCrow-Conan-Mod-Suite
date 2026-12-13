package main

import (
	"encoding/json"
	"fmt"
	"image"
	"image/color"
	"net/http"
	"os"
	"path/filepath"
	"strings"
	"syscall"
	"time"
	"unicode/utf16"
	"unsafe"
)

const (
	metaID         = 126
	filterID       = 127
	pictureID      = 128
	resetPictureID = 129
	detailID       = 130
	profilePicID   = 131
	previewID      = 132
	metaStatusID   = 133
	statsID        = 134
)

var metadata = map[string]WorkshopInfo{}
var settings Settings
var metaBusy, online bool
var requested []string
var cacheInvalid, settingsInvalid bool
var metaResult = make(chan struct {
	M map[string]WorkshopInfo
	E error
}, 1)

type previewResult struct {
	id, path string
	err      error
}

var previewResults = make(chan previewResult, 16)
var pending = map[string]bool{}
var selectedMod Mod
var currentProfile string
var detailsImage, profileImage image.Image
var activeOldProc uintptr
var dragStart = -1
var dragX, dragY int32
var dragging bool
var panels []rect

func readAux() {
	b, e := os.ReadFile(filepath.Join(home, "WorkshopCache.json"))
	if !os.IsNotExist(e) {
		var data map[string]WorkshopInfo
		if e != nil || json.Unmarshal(b, &data) != nil || data == nil {
			cacheInvalid = true
		} else {
			for id, m := range data {
				if validID(id) && id == m.ID && m.Result == 1 && m.App == 440900 {
					metadata[id] = m
				}
			}
		}
	}
	b, e = os.ReadFile(filepath.Join(home, "LauncherSettings.json"))
	if !os.IsNotExist(e) && (e != nil || decodeStrict(b, &settings) != nil) {
		settingsInvalid = true
		settings = Settings{}
	}

}
func rememberProfile(name string) {
	currentProfile = name
	settings.LastProfile = name
	if settingsInvalid {
		status("Einstellungen beschädigt, Speichern gesperrt")
		loadProfileImage()
		return
	}
	if e := saveJSON(filepath.Join(home, "LauncherSettings.json"), settings); e != nil {
		status("Profilwahl konnte nicht gespeichert werden: " + e.Error())
	}
	loadProfileImage()
}
func loadProfileImage() {
	profileImage = nil
	if currentProfile != "" {
		profileImage, _ = readImage(profileImagePath(home, currentProfile))
	}
	invalidate(profilePicID)
}
func invalidate(id int) {
	if h(id) != 0 {
		call(u, "InvalidateRect", h(id), 0, 1)
	}
}
func metadataFetch() {
	if metaBusy {
		return
	}
	ids := workshopIDs(all, active)
	if len(ids) == 0 {
		msg("Keine Workshop-IDs vorhanden.")
		return
	}
	online = false
	requested = ids
	metaBusy = true
	set(h(metaStatusID), "Steam-Daten werden geladen …")
	go func() {
		m, e := fetchWorkshop(&http.Client{Timeout: 15 * time.Second}, "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/", ids)
		metaResult <- struct {
			M map[string]WorkshopInfo
			E error
		}{m, e}
	}()
}
func processResults() {
	select {
	case r := <-metaResult:
		metaBusy = false
		online = len(r.M) > 0
		for id, m := range r.M {
			metadata[id] = m
		}
		cached := 0
		for _, id := range requested {
			if _, ok := r.M[id]; !ok && metadata[id].Title != "" {
				cached++
			}
		}
		var e error
		if !cacheInvalid {
			e = saveJSON(filepath.Join(home, "WorkshopCache.json"), metadata)
		} else {
			e = fmt.Errorf("Cache beschädigt")
		}
		s := fmt.Sprintf("%d neu · %d Cache · %d offen", len(r.M), cached, len(requested)-len(r.M)-cached)
		if r.E != nil {
			s += " · " + workshopError(r.E)
		}
		if e != nil {
			s += " · Cache nicht speicherbar"
		}
		set(h(metaStatusID), s)
		i, j := sel(availID), sel(activeID)
		var previous Mod
		if i >= 0 && i < len(shown) {
			previous = shown[i].Mod
		}
		refreshActive()
		for idx, a := range shown {
			if equal(a.Mod, previous) {
				selectList(availID, idx)
				break
			}
		}
		selectList(activeID, j)
		showDetails(selectedMod)
	default:
	}
	for {
		select {
		case result := <-previewResults:
			id := result.id
			delete(pending, id)
			if selectedMod.ID == id && result.path == previewPath(home, id, metadata[id]) {
				if result.err != nil {
					status("Vorschau nicht verfügbar")
					continue
				}
				detailsImage, _ = readImage(result.path)
				invalidate(previewID)
			}
		default:
			return
		}
	}
}
func showDetails(m Mod) {
	selectedMod = m
	detailsImage = nil
	t := infoLabel(m, metadata)
	if t == "" {
		t = "Mod auswählen"
	}
	s := t
	if m.Pak != "" {
		s += "\r\n" + m.Pak
	}
	if m.ID != "" {
		s += "  ·  ID " + m.ID
	}
	if w := metadata[m.ID]; w.Updated > 0 {
		s += "\r\nWorkshop-Update: " + time.Unix(w.Updated, 0).Format("02.01.2006")
	}
	set(h(detailID), s)
	if numeric.MatchString(m.ID) {
		p := previewPath(home, m.ID, metadata[m.ID])
		detailsImage, _ = readImage(p)
		if detailsImage == nil && !online {
			detailsImage, _ = readImage(filepath.Join(home, "WorkshopPreviews", m.ID+".img"))
		}
		w := metadata[m.ID]
		if detailsImage == nil && online && previewAllowed(w.Preview) && !pending[m.ID] && len(pending) < 4 {
			pending[m.ID] = true
			go func(id, raw, p string) { previewResults <- previewResult{id, p, fetchPreview(raw, p)} }(m.ID, w.Preview, p)
		}
	}
	invalidate(previewID)
}
func isActive(m Mod) bool {
	for _, a := range active {
		if equal(a, m) {
			return true
		}
	}
	return false
}
func availableLabel(m Mod) string {
	state := "○"
	if isActive(m) {
		state = "●"
	}
	tag := m.ID
	if m.Local {
		tag = "lokal"
	}
	return state + "   " + infoLabel(m, metadata) + "   [" + tag + "]"
}
func filterMatch(m Mod, q string, filter int) bool {
	a := isActive(m)
	if filter == 1 && !a || filter == 2 && a {
		return false
	}
	return strings.Contains(strings.ToLower(infoLabel(m, metadata)+" "+m.Pak+" "+m.ID), q)
}
func selectPicture() {
	if currentProfile == "" {
		msg("Bitte zuerst ein Profil speichern oder laden.")
		return
	}
	p := chooseImageFile()
	if p == "" {
		return
	}
	im, e := readImage(p)
	if e != nil {
		errMsg(e)
		return
	}
	b, e := os.ReadFile(p)
	if e == nil {
		e = atomicWrite(profileImagePath(home, currentProfile), b)
	}
	if e != nil {
		errMsg(e)
		return
	}
	profileImage = im
	invalidate(profilePicID)
}
func chooseImageFile() string {
	var b [32768]uint16
	f := utf16.Encode([]rune("Bilder (PNG/JPG)\x00*.png;*.jpg;*.jpeg\x00\x00"))
	of := OFN{Owner: win, Filter: uintptr(unsafe.Pointer(&f[0])), FilterIndex: 1, File: uintptr(unsafe.Pointer(&b[0])), MaxFile: uint32(len(b)), Title: ptr("Profilbild auswählen"), Flags: 0x1000 | 0x800 | 0x8 | 0x80000}
	of.Size = uint32(unsafe.Sizeof(of))
	if call(cd, "GetOpenFileNameW", uintptr(unsafe.Pointer(&of))) == 0 {
		return ""
	}
	return syscall.UTF16ToString(b[:])
}
func activeSubclass(hwnd, m, w, l uintptr) uintptr {
	switch m {
	case 0x201:
		dragStart = sel(activeID)
		dragX = int32(int16(l))
		dragY = int32(int16(l >> 16))
		dragging = false
		r := call(u, "CallWindowProcW", activeOldProc, hwnd, m, w, l)
		dragStart = sel(activeID)
		return r
	case 0x200:
		if dragStart >= 0 && w&1 != 0 {
			dy := int32(int16(l>>16)) - dragY
			dx := int32(int16(l)) - dragX
			if dx > 5 || dx < -5 || dy > 5 || dy < -5 {
				dragging = true
				call(u, "SetCapture", hwnd)
			}
		}
	case 0x202:
		if dragging && dragStart >= 0 {
			hit := send(hwnd, 0x1A9, 0, l)
			to := int(hit & 0xffff)
			from := dragStart
			dragStart = -1
			dragging = false
			call(u, "CallWindowProcW", activeOldProc, hwnd, m, w, l)
			if hit>>16 == 0 && moveMod(active, from, to) {
				dirty = true
				refreshActive()
				selectList(activeID, to)
				showDetails(active[to])
			}
			return 0
		}
		dragStart = -1
		dragging = false
	case 0x215:
		dragStart = -1
		dragging = false
	}
	return call(u, "CallWindowProcW", activeOldProc, hwnd, m, w, l)
}
func drawText(dc uintptr, r rect, s string, fg, ft uintptr, flags uintptr) {
	call(g, "SetBkMode", dc, 1)
	call(g, "SetTextColor", dc, fg)
	old := call(g, "SelectObject", dc, ft)
	call(u, "DrawTextW", dc, ptr(s), ^uintptr(0), uintptr(unsafe.Pointer(&r)), flags|0x800)
	call(g, "SelectObject", dc, old)
}
func drawList(d *drawItem) {
	if d.Item == 0xffffffff {
		return
	}
	i := int(d.Item)
	var m Mod
	var label string
	if d.ID == availID && i < len(shown) {
		m = shown[i].Mod
		label = availableLabel(m)
	} else if d.ID == activeID && i < len(active) {
		m = active[i]
		label = fmt.Sprintf("%02d   %s", i+1, infoLabel(m, metadata))
		if _, e := resolve(m, all); e != nil {
			label += "  [FEHLT]"
		}
	} else {
		return
	}
	b := brushField
	fg := ink
	if i%2 == 1 {
		b = brushPanel
	}
	if d.State&1 != 0 {
		b = brushHover
		fg = gold
	}
	fill(d.DC, d.R, b)
	r := d.R
	r.Left += 9
	r.Right -= 5
	drawText(d.DC, r, label, fg, font, 0x24|0x8000)
	if d.State&0x10 != 0 {
		call(u, "DrawFocusRect", d.DC, uintptr(unsafe.Pointer(&d.R)))
	}
}
func paintImage(dc uintptr, r rect, im image.Image) {
	if im == nil {
		return
	}
	w, h := int(r.Right-r.Left), int(r.Bottom-r.Top)
	if w <= 0 || h <= 0 {
		return
	}
	b := im.Bounds()
	sw, sh := b.Dx(), b.Dy()
	if sw <= 0 || sh <= 0 {
		return
	}
	if w*sh > h*sw {
		w = h * sw / sh
	} else {
		h = w * sh / sw
	}
	if w <= 0 || h <= 0 {
		return
	}
	pix := make([]byte, w*h*4)
	for y := 0; y < h; y++ {
		for x := 0; x < w; x++ {
			c := color.NRGBAModel.Convert(im.At(b.Min.X+x*sw/w, b.Min.Y+y*sh/h)).(color.NRGBA)
			i := (y*w + x) * 4
			pix[i] = c.B
			pix[i+1] = c.G
			pix[i+2] = c.R
			pix[i+3] = 0
		}
	}
	bi := [10]uint32{40, uint32(w), uint32(int32(-h)), 32<<16 | 1, 0, 0, 0, 0, 0, 0}
	call(g, "StretchDIBits", dc, uintptr(r.Left+((r.Right-r.Left)-int32(w))/2), uintptr(r.Top+((r.Bottom-r.Top)-int32(h))/2), uintptr(w), uintptr(h), 0, 0, uintptr(w), uintptr(h), uintptr(unsafe.Pointer(&pix[0])), uintptr(unsafe.Pointer(&bi[0])), 0, 0x00CC0020)
}
func drawPicture(d *drawItem) {
	fill(d.DC, d.R, brushField)
	frame(d.DC, d.R, brushEdge)
	im := detailsImage
	label := "WORKSHOP\r\nVORSCHAU"
	if d.ID == profilePicID {
		im = profileImage
		label = "NIGHTCROW\r\nSERVERPROFIL"
	}
	if im != nil {
		paintImage(d.DC, d.R, im)
	} else {
		r := d.R
		r.Top += (r.Bottom - r.Top) / 3
		drawText(d.DC, r, label, muted, smallFont, 1)
	}
}
func drawBanner(dc uintptr, w int32) {
	fill(dc, rect{10, 10, w - 10, 94}, brushPanel)
	fill(dc, rect{10, 10, 14, 94}, brushGold) // stylized raven silhouette, angular wings
	pts := [][2]int32{{35, 26}, {55, 42}, {70, 34}, {80, 39}, {90, 33}, {111, 20}, {105, 39}, {96, 49}, {82, 52}, {76, 70}, {65, 59}, {50, 53}, {40, 42}}
	old := call(g, "SelectObject", dc, brushGold)
	pen := call(g, "SelectObject", dc, call(g, "GetStockObject", 8))
	call(g, "Polygon", dc, uintptr(unsafe.Pointer(&pts[0])), uintptr(len(pts)))
	call(g, "SelectObject", dc, pen)
	call(g, "SelectObject", dc, old)
}
func resize() {
	if !initUI {
		return
	}
	var r rect
	call(u, "GetClientRect", win, uintptr(unsafe.Pointer(&r)))
	w, ht := int(r.Right), int(r.Bottom)
	if w < 800 || ht < 650 {
		return
	}
	side := 226
	mid := (w - side - 42) / 2
	x2 := side + 18
	x3 := x2 + mid + 10
	right := w - x3 - 12
	listTop := 242
	listH := ht - listTop - 220
	if listH < 80 {
		listH = 80
	}
	bottom := listTop + listH
	move := func(id, x, y, ww, hh int) {
		call(u, "MoveWindow", h(id), uintptr(x), uintptr(y), uintptr(ww), uintptr(hh), 1)
	}
	move(1, 125, 18, w-145, 37)
	move(2, 127, 59, w-147, 22)
	move(3, 20, 109, 105, 23)
	move(gameID, 130, 105, w-365, 28)
	move(browseID, w-225, 104, 100, 31)
	move(scanID, w-117, 104, 105, 31)
	move(4, 22, 153, 190, 25)
	move(profilePicID, 22, 181, 192, 85)
	move(9, 22, 275, 192, 20)
	move(profileID, 22, 298, 192, 280)
	move(loadID, 22, 333, 94, 31)
	move(deleteID, 120, 333, 94, 31)
	move(10, 22, 374, 192, 20)
	move(nameID, 22, 397, 192, 28)
	move(saveID, 22, 433, 94, 31)
	move(newID, 120, 433, 94, 31)
	move(pictureID, 22, 473, 118, 30)
	move(resetPictureID, 145, 473, 69, 30)
	move(11, 22, 515, 192, 22)
	move(currentID, 22, 543, 192, 31)
	move(importID, 22, 579, 192, 31)
	move(backupID, 22, 615, 94, 31)
	move(restoreID, 120, 615, 94, 31)
	move(5, x2, 153, mid, 25)
	move(7, x2, 181, mid, 20)
	move(searchID, x2, 205, mid-145, 28)
	move(filterID, x2+mid-137, 205, 137, 180)
	move(6, x3, 153, right, 25)
	move(12, x3, 181, right, 21)
	move(metaID, x3, 205, 180, 29)
	move(metaStatusID, x3+188, 209, right-188, 22)
	move(availID, x2, listTop, mid, listH)
	move(activeID, x3, listTop, right, listH)
	move(addID, x2, bottom+7, mid/2-3, 33)
	move(workshopID, x2+mid/2+3, bottom+7, mid/2-3, 33)
	move(removeID, x3, bottom+7, right/3-4, 33)
	move(upID, x3+right/3, bottom+7, right/3-4, 33)
	move(downID, x3+right*2/3, bottom+7, right-right*2/3, 33)
	move(clearID, x3, bottom+47, right, 30)
	move(previewID, x2, bottom+47, 125, 75)
	move(detailID, x2+135, bottom+47, mid-135, 77)
	move(statsID, x3, bottom+84, right, 25)
	move(statusID, 22, ht-64, w-450, 28)
	move(8, 22, ht-32, w-44, 22)
	move(applyID, w-418, ht-65, 145, 40)
	move(playID, w-264, ht-65, 252, 40)
	panels = []rect{{10, 145, int32(side), int32(ht - 74)}, {int32(x2 - 8), 145, int32(x2 + mid + 3), int32(ht - 74)}, {int32(x3 - 4), 145, int32(w - 6), int32(ht - 74)}}
	call(u, "InvalidateRect", win, 0, 1)
}
