package main

import (
	"fmt"
	"os"
	"path/filepath"
	"runtime"
	"strings"
	"syscall"
	"unsafe"
)

var u = syscall.NewLazyDLL("user32.dll")
var k = syscall.NewLazyDLL("kernel32.dll")
var g = syscall.NewLazyDLL("gdi32.dll")
var sh = syscall.NewLazyDLL("shell32.dll")
var cd = syscall.NewLazyDLL("comdlg32.dll")

//go:uintptrescapes
func call(d *syscall.LazyDLL, n string, a ...uintptr) uintptr {
	r, _, _ := d.NewProc(n).Call(a...)
	return r
}
func ptr(s string) uintptr { p, _ := syscall.UTF16PtrFromString(s); return uintptr(unsafe.Pointer(p)) }

//go:uintptrescapes
func send(h, m, w, l uintptr) uintptr { return call(u, "SendMessageW", h, m, w, l) }
func set(h uintptr, s string)         { call(u, "SetWindowTextW", h, ptr(s)) }
func get(h uintptr) string {
	n := call(u, "GetWindowTextLengthW", h)
	b := make([]uint16, n+1)
	call(u, "GetWindowTextW", h, uintptr(unsafe.Pointer(&b[0])), n+1)
	return syscall.UTF16ToString(b)
}
func msg(s string) { call(u, "MessageBoxW", win, ptr(s), ptr("NightCrow | Conan Mod Manager"), 0x40) }
func errMsg(e error) {
	if e != nil {
		call(u, "MessageBoxW", win, ptr(e.Error()), ptr("NightCrow | Fehler"), 0x10)
	}
}
func confirm(s string) bool {
	return call(u, "MessageBoxW", win, ptr(s), ptr("NightCrow | Bestätigung"), 0x124) == 6
}
func launch(uri string) error {
	r := call(sh, "ShellExecuteW", win, ptr("open"), ptr(uri), 0, 0, 1)
	if r <= 32 {
		return fmt.Errorf("Öffnen fehlgeschlagen (Code %d)", r)
	}
	return nil
}
func reg(root syscall.Handle, key, name string) string {
	var h syscall.Handle
	p, _ := syscall.UTF16PtrFromString(key)
	if syscall.RegOpenKeyEx(root, p, 0, 0x20019, &h) != nil {
		return ""
	}
	defer syscall.RegCloseKey(h)
	n, _ := syscall.UTF16PtrFromString(name)
	var size, t uint32
	if syscall.RegQueryValueEx(h, n, nil, &t, nil, &size) != nil || size < 2 || size > 65536 {
		return ""
	}
	b := make([]uint16, (size+1)/2)
	if syscall.RegQueryValueEx(h, n, nil, &t, (*byte)(unsafe.Pointer(&b[0])), &size) != nil {
		return ""
	}
	return syscall.UTF16ToString(b)
}
func roots() []string {
	return []string{reg(0x80000001, `Software\Valve\Steam`, "SteamPath"), reg(0x80000002, `SOFTWARE\WOW6432Node\Valve\Steam`, "InstallPath"), reg(0x80000002, `SOFTWARE\Valve\Steam`, "InstallPath"), filepath.Join(os.Getenv("ProgramFiles(x86)"), "Steam"), filepath.Join(os.Getenv("ProgramFiles"), "Steam")}
}
func gameRunning() (bool, error) {
	h, e := syscall.CreateToolhelp32Snapshot(2, 0)
	if e != nil {
		return false, e
	}
	defer syscall.CloseHandle(h)
	var p syscall.ProcessEntry32
	p.Size = uint32(unsafe.Sizeof(p))
	if e = syscall.Process32First(h, &p); e != nil {
		return false, e
	}
	for {
		n := strings.ToLower(syscall.UTF16ToString(p.ExeFile[:]))
		if strings.Contains(n, "conansandbox") || n == "conanexiles.exe" || n == "conan exiles.exe" {
			return true, nil
		}
		e = syscall.Process32Next(h, &p)
		if e != nil {
			if e == syscall.Errno(18) {
				return false, nil
			}
			return false, e
		}
	}
}

var win, font, headingFont, smallFont uintptr
var brushBG, brushPanel, brushField, brushButton, brushHover, brushGold, brushEdge uintptr

func rgb(r, g, b uintptr) uintptr { return r | g<<8 | b<<16 }

var ink = rgb(232, 224, 211)
var muted = rgb(168, 160, 148)
var gold = rgb(213, 168, 96)

func brush(c uintptr) uintptr { return call(g, "CreateSolidBrush", c) }

type rect struct{ Left, Top, Right, Bottom int32 }

func fill(dc uintptr, r rect, b uintptr)  { call(u, "FillRect", dc, uintptr(unsafe.Pointer(&r)), b) }
func frame(dc uintptr, r rect, b uintptr) { call(u, "FrameRect", dc, uintptr(unsafe.Pointer(&r)), b) }
func useFont(id int, f uintptr)           { send(h(id), 0x30, f, 1) }

type drawItem struct {
	Type, ID, Item, Action, State uint32
	Hwnd, DC                      uintptr
	R                             rect
	Data                          uintptr
}

func drawButton(d *drawItem) {
	r := d.R
	primary := d.ID == playID
	b, fg := brushButton, ink
	if primary {
		b, fg = brushGold, rgb(27, 21, 14)
	}
	if d.State&1 != 0 {
		b = brushHover
		fg = ink
	}
	fill(d.DC, r, b)
	if primary {
		frame(d.DC, r, brushGold)
	} else {
		frame(d.DC, r, brushEdge)
	}
	call(g, "SetBkMode", d.DC, 1)
	call(g, "SetTextColor", d.DC, fg)
	old := call(g, "SelectObject", d.DC, font)
	if primary {
		call(g, "SelectObject", d.DC, smallFont)
	}
	label := get(d.Hwnd)
	call(u, "DrawTextW", d.DC, ptr(label), ^uintptr(0), uintptr(unsafe.Pointer(&r)), 0x25|0x800)
	call(g, "SelectObject", d.DC, old)
	if d.State&0x10 != 0 {
		r.Left += 4
		r.Top += 4
		r.Right -= 4
		r.Bottom -= 4
		call(u, "DrawFocusRect", d.DC, uintptr(unsafe.Pointer(&r)))
	}
}

var controls = map[int]uintptr{}
var libs []string
var game, home, storePath string
var all []Installed
var shown []Installed
var active []Mod
var store Store
var storeOK = true
var dirty bool
var initUI bool

const (
	gameID     = 101
	scanID     = 102
	browseID   = 103
	profileID  = 104
	nameID     = 105
	saveID     = 106
	loadID     = 107
	deleteID   = 108
	searchID   = 109
	availID    = 110
	activeID   = 111
	addID      = 112
	removeID   = 113
	upID       = 114
	downID     = 115
	importID   = 116
	currentID  = 117
	clearID    = 118
	applyID    = 119
	playID     = 120
	statusID   = 121
	workshopID = 122
	backupID   = 123
	newID      = 124
	restoreID  = 125
)

func h(id int) uintptr { return controls[id] }
func status(s string)  { set(h(statusID), s) }
func makeControl(id int, cls, txt string, x, y, w, ht int, style uintptr) {
	hw := call(u, "CreateWindowExW", 0, ptr(cls), ptr(txt), 0x50000000|style, uintptr(x), uintptr(y), uintptr(w), uintptr(ht), win, uintptr(id), call(k, "GetModuleHandleW", 0), 0)
	controls[id] = hw
	send(hw, 0x30, font, 1)
}
func button(id int, s string, x, y, w int) { makeControl(id, "BUTTON", s, x, y, w, 31, 0x10000|0xB) }
func sel(id int) int                       { return int(int32(send(h(id), 0x188, 0, 0))) }
func selectList(id, i int)                 { send(h(id), 0x186, uintptr(i), 0) }
func refreshProfiles() {
	send(h(profileID), 0x14b, 0, 0)
	for _, p := range store.Profiles {
		send(h(profileID), 0x143, 0, ptr(p.Name))
	}
	if len(store.Profiles) > 0 {
		send(h(profileID), 0x14e, 0, 0)
	}
}
func refreshAvailable() {
	q := strings.ToLower(get(h(searchID)))
	filter := int(int32(send(h(filterID), 0x147, 0, 0)))
	shown = nil
	send(h(availID), 0x184, 0, 0)
	for _, a := range all {
		if filterMatch(a.Mod, q, filter) {
			shown = append(shown, a)
			send(h(availID), 0x180, 0, ptr(availableLabel(a.Mod)))
		}
	}
}
func refreshActive() {
	send(h(activeID), 0x184, 0, 0)
	missing := 0
	inactive := 0
	for i, m := range active {
		if _, e := resolve(m, all); e != nil {
			missing++
		}
		send(h(activeID), 0x180, 0, ptr(fmt.Sprintf("%02d %s", i+1, infoLabel(m, metadata))))
	}
	for _, m := range all {
		if !isActive(m.Mod) {
			inactive++
		}
	}
	status(fmt.Sprintf("%d installiert | %d aktiv | %d fehlen | %s", len(all), len(active), missing, map[bool]string{true: "ungespeichert", false: "bereit"}[dirty]))
	set(h(statsID), fmt.Sprintf("%d AKTIV   /   %d INAKTIV   /   %d FEHLEN", len(active), inactive, missing))
	refreshAvailable()
}
func rescan() {
	game = strings.TrimSpace(get(h(gameID)))
	if !isGame(game) {
		gs := findGames(libraryPaths(roots()))
		if len(gs) == 1 {
			game = gs[0]
			set(h(gameID), game)
		} else if len(gs) > 1 {
			status("Mehrere Installationen gefunden. Bitte Spielordner auswählen.")
			return
		} else {
			status("Conan nicht gefunden. Bitte Spielordner angeben.")
			return
		}
	}
	libs = libraryPaths(roots())
	if strings.EqualFold(filepath.Base(filepath.Dir(game)), "common") && strings.EqualFold(filepath.Base(filepath.Dir(filepath.Dir(game))), "steamapps") {
		libs = append([]string{filepath.Dir(filepath.Dir(filepath.Dir(game)))}, libs...)
	}
	all = scan(libs, game)
	refreshAvailable()
	refreshActive()
}
func chooseFolder() string {
	type BI struct {
		Owner, Root, Display, Title uintptr
		Flags                       uint32
		Callback, Param             uintptr
		Image                       int32
	}
	var b [260]uint16
	title, _ := syscall.UTF16PtrFromString("Conan Exiles Spielordner wählen")
	bi := BI{Owner: win, Display: uintptr(unsafe.Pointer(&b[0])), Title: uintptr(unsafe.Pointer(title)), Flags: 0x41}
	p := call(sh, "SHBrowseForFolderW", uintptr(unsafe.Pointer(&bi)))
	if p == 0 {
		return ""
	}
	defer call(syscall.NewLazyDLL("ole32.dll"), "CoTaskMemFree", p)
	if call(sh, "SHGetPathFromIDListW", p, uintptr(unsafe.Pointer(&b[0]))) == 0 {
		return ""
	}
	return syscall.UTF16ToString(b[:])
}

type OFN struct {
	Size                                         uint32
	Owner, Instance, Filter, CustomFilter        uintptr
	MaxCustomFilter, FilterIndex                 uint32
	File                                         uintptr
	MaxFile                                      uint32
	FileTitle                                    uintptr
	MaxFileTitle                                 uint32
	InitialDir, Title                            uintptr
	Flags                                        uint32
	FileOffset, FileExtension                    uint16
	DefExt, CustomData, Hook, Template, Reserved uintptr
	Reserved2, FlagsEx                           uint32
}

func chooseFile() string {
	var b [32768]uint16
	f := []uint16{'M', 'o', 'd', 'l', 'i', 's', 't', 'e', 'n', 0, '*', '.', 't', 'x', 't', 0, 'A', 'l', 'l', 'e', 0, '*', '.', '*', 0, 0}
	of := OFN{Owner: win, Filter: uintptr(unsafe.Pointer(&f[0])), FilterIndex: 1, File: uintptr(unsafe.Pointer(&b[0])), MaxFile: uint32(len(b)), Title: ptr("Modliste importieren"), Flags: 0x1000 | 0x800 | 0x8 | 0x80000}
	of.Size = uint32(unsafe.Sizeof(of))
	if call(cd, "GetOpenFileNameW", uintptr(unsafe.Pointer(&of))) == 0 {
		return ""
	}
	return syscall.UTF16ToString(b[:])
}
func discard() bool { return !dirty || confirm("Ungespeicherte Änderungen verwerfen?") }
func importFile(p string) {
	if !discard() {
		return
	}
	s, e := readText(p)
	if e != nil {
		errMsg(e)
		return
	}
	m, e := importList(s, all)
	if e != nil {
		errMsg(e)
		return
	}
	active = m
	dirty = true
	refreshActive()
}
func apply(play bool) {
	running, e := gameRunning()
	if e != nil {
		errMsg(e)
		return
	}
	if running {
		msg("Bitte Conan vollständig beenden, bevor du die Modliste änderst.")
		return
	}
	game = strings.TrimSpace(get(h(gameID)))
	if !isGame(game) {
		msg("Bitte zuerst den gültigen Spielordner wählen.")
		return
	}
	rescan()
	if len(active) == 0 && !confirm("Leere Modliste anwenden (Vanilla)? Modded Spielstände nicht ohne passende Mods laden!") {
		return
	}
	if len(active) > 0 && !confirm(fmt.Sprintf("%d Mods in dieser Reihenfolge anwenden?\nDie bisherige Liste wird gesichert.", len(active))) {
		return
	}
	running, e = gameRunning()
	if e != nil || running {
		msg("Spielstatus nicht sicher: Änderung abgebrochen.")
		return
	}
	guard := func() error {
		running, e := gameRunning()
		if e != nil || running {
			return fmt.Errorf("Spielstatus nicht sicher")
		}
		if play {
			gs := findGames(libraryPaths(roots()))
			if len(gs) != 1 || norm(filepath.Clean(gs[0])) != norm(filepath.Clean(game)) {
				return fmt.Errorf("Steam-Startziel nicht eindeutig. Keine Änderung.")
			}
		}
		return nil
	}
	b, e := applyGuarded(game, filepath.Join(home, "Backups"), active, all, guard)
	if e != nil {
		errMsg(e)
		return
	}
	status("Modliste angewendet. Backup: " + filepath.Base(b))
	if play {
		gs := findGames(libraryPaths(roots()))
		if len(gs) != 1 || norm(filepath.Clean(gs[0])) != norm(filepath.Clean(game)) {
			msg("Modliste angewendet. Steam-Startziel nicht eindeutig. Bitte Conan in Steam manuell starten.")
			return
		}
		if e = launch("steam://run/440900"); e != nil {
			errMsg(e)
		}
	} else {
		msg("Modliste erfolgreich angewendet. Conan kann jetzt gestartet werden.")
	}
}
func command(id, code int) {
	switch id {
	case metaID:
		metadataFetch()
	case filterID:
		if code == 1 {
			refreshAvailable()
		}
	case pictureID:
		selectPicture()
	case resetPictureID:
		if currentProfile != "" && confirm("Profilbild entfernen?") {
			e := os.Remove(profileImagePath(home, currentProfile))
			if e != nil && !os.IsNotExist(e) {
				errMsg(e)
			}
			loadProfileImage()
		}
	case scanID:
		rescan()
	case browseID:
		if p := chooseFolder(); p != "" {
			set(h(gameID), p)
			rescan()
		}
	case searchID:
		if code == 0x300 {
			refreshAvailable()
		}
	case availID:
		if code == 1 {
			if i := sel(availID); i >= 0 && i < len(shown) {
				showDetails(shown[i].Mod)
			}
		}
		if code == 2 {
			command(addID, 0)
		}
	case activeID:
		if code == 1 {
			if i := sel(activeID); i >= 0 && i < len(active) {
				showDetails(active[i])
			}
		}
		if code == 2 {
			command(removeID, 0)
		}
	case addID:
		i := sel(availID)
		if i >= 0 && i < len(shown) {
			m := shown[i].Mod
			for _, a := range active {
				if equal(a, m) {
					return
				}
			}
			active = append(active, m)
			dirty = true
			refreshActive()
			selectList(activeID, len(active)-1)
		}
	case removeID:
		i := sel(activeID)
		if i >= 0 && i < len(active) {
			active = append(active[:i], active[i+1:]...)
			dirty = true
			refreshActive()
			if i == len(active) {
				i--
			}
			selectList(activeID, i)
		}
	case upID, downID:
		i := sel(activeID)
		j := i - 1
		if id == downID {
			j = i + 1
		}
		if i >= 0 && i < len(active) && j >= 0 && j < len(active) {
			active[i], active[j] = active[j], active[i]
			dirty = true
			refreshActive()
			selectList(activeID, j)
		}
	case newID, clearID:
		if discard() {
			active = nil
			dirty = true
			if id == newID {
				set(h(nameID), "")
				currentProfile = ""
				loadProfileImage()
			}
			refreshActive()
		}
	case importID:
		if p := chooseFile(); p != "" {
			importFile(p)
		}
	case currentID:
		if !isGame(get(h(gameID))) {
			msg("Bitte zuerst Conan finden.")
			return
		}
		importFile(filepath.Join(get(h(gameID)), "ConanSandbox", "Mods", "modlist.txt"))
	case loadID:
		i := int(int32(send(h(profileID), 0x147, 0, 0)))
		if i >= 0 && i < len(store.Profiles) && discard() {
			p := store.Profiles[i]
			active = append([]Mod{}, p.Mods...)
			set(h(nameID), p.Name)
			rememberProfile(p.Name)
			dirty = false
			refreshActive()
		}
	case saveID:
		if !storeOK {
			msg("Profildatei ist beschädigt. Bitte sichern und korrigieren; Speichern gesperrt.")
			return
		}
		n := strings.TrimSpace(get(h(nameID)))
		if n == "" {
			msg("Bitte Profilnamen eingeben.")
			return
		}
		next := Store{Version: 1, Profiles: append([]Profile{}, store.Profiles...)}
		p := Profile{n, append([]Mod{}, active...)}
		i := -1
		for j, a := range next.Profiles {
			if strings.EqualFold(a.Name, n) {
				i = j
				break
			}
		}
		if i >= 0 {
			if !confirm("Profil überschreiben: " + n + "?") {
				return
			}
			next.Profiles[i] = p
		} else {
			i = len(next.Profiles)
			next.Profiles = append(next.Profiles, p)
		}
		if e := saveStore(storePath, next); e != nil {
			errMsg(e)
			return
		}
		store = next
		rememberProfile(n)
		dirty = false
		refreshProfiles()
		send(h(profileID), 0x14e, uintptr(i), 0)
		refreshActive()
	case deleteID:
		if !storeOK {
			return
		}
		i := int(int32(send(h(profileID), 0x147, 0, 0)))
		if i >= 0 && i < len(store.Profiles) && confirm("Gespeichertes Profil löschen?") {
			next := Store{Version: 1, Profiles: append([]Profile{}, store.Profiles...)}
			next.Profiles = append(next.Profiles[:i], next.Profiles[i+1:]...)
			if e := saveStore(storePath, next); e != nil {
				errMsg(e)
				return
			}
			if strings.EqualFold(settings.LastProfile, store.Profiles[i].Name) {
				rememberProfile("")
			}
			store = next
			refreshProfiles()
		}
	case applyID:
		apply(false)
	case playID:
		apply(true)
	case workshopID:
		if numeric.MatchString(selectedMod.ID) {
			errMsg(launch("https://steamcommunity.com/sharedfiles/filedetails/?id=" + selectedMod.ID))
		} else {
			errMsg(launch("https://steamcommunity.com/app/440900/workshop/"))
		}
	case backupID:
		p := filepath.Join(home, "Backups")
		if e := os.MkdirAll(p, 0755); e != nil {
			errMsg(e)
			return
		}
		errMsg(launch(p))
	case restoreID:
		msg("Backup über 'Import TXT' auswählen. Danach prüfen und anwenden. Dadurch werden alte Pfade neu aufgelöst.")
	}
}
func layout() {
	for _, v := range []struct {
		id    int
		label string
	}{{1, "NIGHTCROW  /  CONAN"}, {2, "LAUNCHER EDITION   /   ENHANCED   /   PORTABLE   /   1.2"}, {3, "SPIELORDNER"}, {4, "01  /  SERVERPROFILE"}, {5, "02  /  MOD-BIBLIOTHEK"}, {6, "03  /  LOAD ORDER"}, {7, "Suche: Titel, PAK oder Workshop-ID"}, {8, "Modliste vor dem Start anwenden · Steam-Downloads bleiben unverändert"}, {9, "Gespeicherte Profile"}, {10, "Profilname"}, {11, "DATEIEN & BACKUPS"}, {12, "Ziehen zum Sortieren · oben zuerst"}, {detailID, "Mod auswählen"}, {metaStatusID, "Offline / Cache"}, {statsID, ""}, {statusID, "Bereit"}} {
		makeControl(v.id, "STATIC", v.label, 0, 0, 100, 24, 0)
	}
	useFont(1, headingFont)
	for _, id := range []int{2, 4, 5, 6, 11, statsID, statusID} {
		useFont(id, smallFont)
	}
	for _, id := range []int{gameID, nameID, searchID} {
		makeControl(id, "EDIT", "", 0, 0, 100, 28, 0x10000|0x800000|0x80)
	}
	for _, id := range []int{profileID, filterID} {
		makeControl(id, "COMBOBOX", "", 0, 0, 100, 180, 0x10000|3|0x200000)
	}
	for _, s := range []string{"Alle Mods", "Aktive Mods", "Inaktive Mods"} {
		send(h(filterID), 0x143, 0, ptr(s))
	}
	send(h(filterID), 0x14e, 0, 0)
	for _, id := range []int{availID, activeID} {
		makeControl(id, "LISTBOX", "", 0, 0, 100, 100, 0x10000|0x200000|1|0x10|0x40)
		send(h(id), 0x1A0, 0, 29)
	}
	for _, id := range []int{profilePicID, previewID} {
		makeControl(id, "STATIC", "", 0, 0, 100, 80, 0xD)
	}
	for _, v := range []struct {
		id    int
		label string
	}{{browseID, "Ordner …"}, {scanID, "Neu scannen"}, {loadID, "Laden"}, {deleteID, "Löschen"}, {saveID, "Speichern"}, {newID, "Neu"}, {pictureID, "Profilbild …"}, {resetPictureID, "Entfernen"}, {currentID, "Aktuelle Liste importieren"}, {importID, "TXT importieren"}, {backupID, "Backups"}, {restoreID, "Hilfe"}, {metaID, "Workshop-Daten laden"}, {addID, "Hinzufügen  >"}, {workshopID, "Workshop öffnen"}, {removeID, "Entfernen"}, {upID, "Nach oben"}, {downID, "Nach unten"}, {clearID, "Liste leeren / Vanilla"}, {applyID, "Nur anwenden"}, {playID, "ANWENDEN & SPIELEN"}} {
		button(v.id, v.label, 0, 0, 100)
	}
	activeOldProc = call(u, "SetWindowLongPtrW", h(activeID), ^uintptr(3), syscall.NewCallback(activeSubclass))
	theme := syscall.NewLazyDLL("uxtheme.dll").NewProc("SetWindowTheme")
	if theme.Find() == nil {
		for _, id := range []int{availID, activeID, profileID, filterID, gameID, nameID, searchID} {
			theme.Call(h(id), ptr("DarkMode_Explorer"), 0)
		}
	}
	initUI = true
	resize()
	call(u, "SetTimer", win, 1, 200, 0)
}

type WClass struct {
	Size, Style                                             uint32
	WndProc                                                 uintptr
	ClsExtra, WndExtra                                      int32
	Instance, Icon, Cursor, Background, Menu, Class, IconSm uintptr
}
type MSG struct {
	Hwnd           uintptr
	Message        uint32
	WParam, LParam uintptr
	Time           uint32
	X, Y           int32
	Private        uint32
}

func wndProc(hwnd, m, w, l uintptr) uintptr {
	switch m {
	case 0x5:
		resize()
		return 0
	case 0x24: // WM_GETMINMAXINFO
		if l != 0 {
			p := (*[10]int32)(unsafe.Pointer(l))
			p[6] = 1000
			p[7] = 775
		}
		return 0
	case 0x113:
		processResults()
		return 0
	case 0x14:
		var r rect
		call(u, "GetClientRect", hwnd, uintptr(unsafe.Pointer(&r)))
		fill(w, r, brushBG)
		for _, p := range panels {
			fill(w, p, brushPanel)
		}
		drawBanner(w, r.Right)
		fill(w, rect{10, 140, r.Right - 10, 142}, brushGold)
		return 1
	case 0x135: // WM_CTLCOLORBTN
		return brushPanel
	case 0x133, 0x134: // edit, listbox
		call(g, "SetTextColor", w, ink)
		call(g, "SetBkColor", w, rgb(19, 20, 23))
		return brushField
	case 0x138: // static
		id := int(call(u, "GetDlgCtrlID", l))
		c := ink
		switch id {
		case 1, 4, 5, 6, 11, statsID:
			c = gold
		case 2, 7, 8, 9, 10, 12, metaStatusID:
			c = muted
		case statusID:
			c = gold
		}
		call(g, "SetTextColor", w, c)
		call(g, "SetBkMode", w, 2)
		switch id {
		case 1, 2, 4, 5, 6, 7, 9, 10, 11, 12, detailID, metaStatusID, statsID:
			call(g, "SetBkColor", w, rgb(35, 36, 40))
			return brushPanel
		default:
			call(g, "SetBkColor", w, rgb(25, 26, 29))
			return brushBG
		}
	case 0x2B: // WM_DRAWITEM, owner-drawn buttons
		d := (*drawItem)(unsafe.Pointer(l))
		if d != nil {
			switch d.Type {
			case 4:
				drawButton(d)
				return 1
			case 2:
				drawList(d)
				return 1
			case 5:
				drawPicture(d)
				return 1
			}
		}
	case 0x2c:
		if l != 0 {
			p := (*[5]uint32)(unsafe.Pointer(l))
			if p[0] == 2 {
				p[4] = 29
				return 1
			}
		}
	case 0x111:
		if initUI {
			command(int(w&0xffff), int((w>>16)&0xffff))
		}
		return 0
	case 0x10:
		if !dirty || confirm("Ungespeicherte Profiländerungen verwerfen und schließen?") {
			call(u, "DestroyWindow", hwnd)
		}
		return 0
	case 2:
		call(u, "PostQuitMessage", 0)
		return 0
	}
	return call(u, "DefWindowProcW", hwnd, m, w, l)
}
func main() {
	runtime.LockOSThread()
	ole := syscall.NewLazyDLL("ole32.dll")
	call(ole, "CoInitializeEx", 0, 2)
	defer call(ole, "CoUninitialize")
	exe, e := os.Executable()
	if e != nil {
		return
	}
	home = filepath.Dir(exe)
	readAux()
	storePath = filepath.Join(home, "Profiles.json")
	store, e = loadStore(storePath)
	if e != nil {
		storeOK = false
		store = Store{Version: 1}
	}
	inst := call(k, "GetModuleHandleW", 0)
	cn, _ := syscall.UTF16PtrFromString("NightCrowConanManager")
	brushBG = brush(rgb(25, 26, 29))
	brushPanel = brush(rgb(35, 36, 40))
	brushField = brush(rgb(19, 20, 23))
	brushButton = brush(rgb(47, 48, 53))
	brushHover = brush(rgb(80, 65, 46))
	brushGold = brush(gold)
	brushEdge = brush(rgb(88, 78, 64))
	wc := WClass{Size: uint32(unsafe.Sizeof(WClass{})), WndProc: syscall.NewCallback(wndProc), Instance: inst, Cursor: call(u, "LoadCursorW", 0, 32512), Background: brushBG, Class: uintptr(unsafe.Pointer(cn))}
	if call(u, "RegisterClassExW", uintptr(unsafe.Pointer(&wc))) == 0 {
		return
	}
	win = call(u, "CreateWindowExW", 0, uintptr(unsafe.Pointer(cn)), ptr("NightCrow – Conan Mod Manager 1.2 | Launcher Edition"), 0x00CF0000, 0x80000000, 0x80000000, 1250, 820, 0, 0, inst, 0)
	if win == 0 {
		return
	}
	// Dark native title bar on supported Windows versions; otherwise keep system chrome.
	dwm := syscall.NewLazyDLL("dwmapi.dll").NewProc("DwmSetWindowAttribute")
	if dwm.Find() == nil {
		v := uint32(1)
		dwm.Call(win, 20, uintptr(unsafe.Pointer(&v)), 4)
	}
	font = call(g, "CreateFontW", uintptr(16), 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, ptr("Segoe UI"))
	headingFont = call(g, "CreateFontW", 30, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 5, 0, ptr("Segoe UI"))
	smallFont = call(g, "CreateFontW", 16, 0, 0, 0, 600, 0, 0, 0, 1, 0, 0, 5, 0, ptr("Segoe UI"))
	layout()
	refreshProfiles()
	rescan()
	if isGame(game) {
		p := filepath.Join(game, "ConanSandbox", "Mods", "modlist.txt")
		if s, e := readText(p); e == nil {
			if a, e := importList(s, all); e == nil {
				active = a
			} else {
				errMsg(e)
			}
		}
	}
	if storeOK && settings.LastProfile != "" {
		for i, p := range store.Profiles {
			if strings.EqualFold(p.Name, settings.LastProfile) {
				active = append([]Mod{}, p.Mods...)
				currentProfile = p.Name
				set(h(nameID), p.Name)
				send(h(profileID), 0x14e, uintptr(i), 0)
				loadProfileImage()
				break
			}
		}
	}
	refreshActive()
	call(u, "ShowWindow", win, 5)
	call(u, "UpdateWindow", win)
	if !storeOK {
		msg("Profiles.json konnte nicht gelesen werden. Die Datei bleibt unverändert; Profilspeicherung ist gesperrt.")
	}
	if !isGame(game) {
		status("Conan nicht eindeutig gefunden. Bitte Spielordner auswählen und scannen.")
	}
	var m MSG
	for {
		r := int32(call(u, "GetMessageW", uintptr(unsafe.Pointer(&m)), 0, 0, 0))
		if r <= 0 {
			break
		}
		if call(u, "IsDialogMessageW", win, uintptr(unsafe.Pointer(&m))) == 0 {
			call(u, "TranslateMessage", uintptr(unsafe.Pointer(&m)))
			call(u, "DispatchMessageW", uintptr(unsafe.Pointer(&m)))
		}
	}
	for _, o := range []uintptr{font, headingFont, smallFont, brushBG, brushPanel, brushField, brushButton, brushHover, brushGold, brushEdge} {
		call(g, "DeleteObject", o)
	}
}
