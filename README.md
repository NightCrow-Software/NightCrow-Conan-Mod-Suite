# NightCrow – Conan Mod Manager / Mod Suite

Entwicklungsbasis: 1.2 Launcher Edition, 13.12.2026. Ziel: Version 2.0 als portabler, deutschsprachiger Gaming-Launcher zur Verwaltung und Auswahl von Modprofilen vor Spielstart.

## Bestand
Go, Windows-x64, native Win32-Oberfläche, keine externen Go-Bibliotheken. Originalquellen in Source/; `docs/Original-README-1.2.txt` dokumentiert die vorhandene App. Noch kein neues UI-Framework ausgewählt.

## Reproduzieren
Go 1.23.2 wurde für den ursprünglichen Build verwendet. Auf dem Entwicklungsrechner eine geeignete Go-Version vorab prüfen; für spätere Releases unterstützte Version pinnen. Keine Installation durch dieses Paket.

In PowerShell vom Projektstamm:
```powershell
.\scripts\Test.ps1
.\scripts\Build.ps1
```
Falls lokale Skriptrichtlinien die Ausführung verhindern, die Befehle aus den Skripten manuell ausführen; keine Richtlinien global ändern.

Alternativ in Source/:
```powershell
go test -count=1 -v core.go workshop.go core_test.go workshop_test.go
go build -ldflags="-s -w -H=windowsgui" -o ../build/NightCrow-Conan-Mod-Manager.exe core.go workshop.go main_windows.go launcher_windows.go
```
Für die manuelle Alternative `build` vorher anlegen. Die Skripte starten weder Conan noch die Anwendung.

## Dokumentation
- AGENTS.md: dauerhafte Regeln
- CODEX-STARTAUFTRAG.txt: erster Auftrag F00
- docs/ARCHITEKTUR.md: Inventar und Entscheidungspunkte
- docs/ROADMAP.md: Entwicklungsphasen und Akzeptanzkriterien
- docs/ABNAHME.md: historische und offene Prüfpunkte
- docs/TESTPLAN.md: Regression, Sicherheit, Live-Abnahme
- docs/Uebergabe-Testbericht.txt: erneuter Test/Cross-Build
- docs/Original-*: Originaldokumentation

Keine produktiven Profile oder Spielmoddateien sind enthalten. Original-ZIPs befinden sich außerhalb des Projektstamms. Keine neue Release-Freigabe.
