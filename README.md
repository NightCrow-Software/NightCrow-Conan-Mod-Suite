# NightCrow Conan Mod Suite 2.0.0

Portabler WPF-Launcher für Windows 11 x64 und Conan Exiles. [Startanleitung](docs/START-2.0.md) · [F08-Abnahme](docs/F08-BERICHT.md) · [Testplan](docs/TESTPLAN.md)

Mit PowerShell im Projektstamm den Launcher bauen und prüfen

```powershell
./scripts/Compare.ps1
./scripts/Publish-Launcher.ps1
& ./build/Launcher-2.0.0/NightCrow.ConanModSuite.exe --self-test | Out-Null
if ($LASTEXITCODE) { throw 'Selbsttest fehlgeschlagen' }
```

Den gesamten Ausgabeordner separat verwenden. Vor Änderungen eine eigene Sicherung von Profiles.json und modlist.txt aufbewahren. Die Anwendung ist unsigniert. Die Freigabe umfasst einen privaten Entwurf.

## Historische Entwicklungsstände

> [Korrigierte Zwischenabnahme](docs/ZWISCHENABNAHME.md) · 11/11 bestanden. F01 praktisch abgenommen. WPF lädt das bestehende Profil mit 67 Einträgen. Die Projektleitung bestätigt die Übereinstimmung aller 67 Positionen mit Go. Frühere Statusangaben unten sind historisch.

Entwicklungsbasis: 1.2 Launcher Edition, 13.12.2026. Ziel: Version 2.0 als portabler, deutschsprachiger Gaming-Launcher zur Verwaltung und Auswahl von Modprofilen vor Spielstart.

## Bestand
Go, Windows-x64, native Win32-Oberfläche, keine externen Go-Bibliotheken. Originalquellen in Source/; `docs/Original-README-1.2.txt` dokumentiert die vorhandene App. Die separate WPF-Prüfansicht in Migration/Desktop ist ausschließlich für die F02-Abnahme gedacht. Sie ändert keine Spiel- oder Profildateien. Für die portable Prüfung den vollständigen Ausgabeordner kopieren.

## Reproduzieren
Go 1.23.2 wurde für den ursprünglichen Build verwendet. Geprüfte Toolchains sind Go 1.27.4 und .NET SDK 10.0.405 für die Migration. Keine Installation durch dieses Paket.

In PowerShell vom Projektstamm:
```powershell
.\scripts\Test.ps1
.\scripts\Build.ps1
```
Falls lokale Skriptrichtlinien die Ausführung verhindern, die Befehle aus den Skripten manuell ausführen; keine Richtlinien global ändern.

Alternativ in Source/:
```powershell
go test -count=1 -v core.go workshop.go core_test.go workshop_test.go regression_test.go
go build -trimpath -buildvcs=false -ldflags="-s -w -H=windowsgui" -o ../build/NightCrow-Conan-Mod-Manager.exe core.go workshop.go main_windows.go launcher_windows.go
```
Für die manuelle Alternative `build` vorher anlegen. Die Skripte starten weder Conan noch die Anwendung.

## F02 prüfen

In PowerShell vom Projektstamm zuerst die Go-Tests und den Build oben ausführen, anschließend:

~~~powershell
./scripts/Compare.ps1
./scripts/Publish-Check.ps1
& ./build/ProfileCheck/NightCrow.ProfileCheck.exe --self-test | Out-Null
if ($LASTEXITCODE) { throw "Selbsttest fehlgeschlagen" }
~~~

Für die manuelle Abnahme NightCrow.ProfileCheck.exe im Ordner build/ProfileCheck öffnen und eine **Testkopie** einer Profiles.json wählen. Der Dialog prüft die Struktur und zeigt die gespeicherte Reihenfolge an. Es gibt keine automatische Spielsuche oder Anwendung. Die Go-Anwendung bleibt die funktionale Referenz. F01/F02 sind mit 11/11 Punkten praktisch abgenommen.

## Dokumentation

- [F00-Bestandsaufnahme](docs/F00-BERICHT.md)
- [F01-Stabilisierung](docs/F01-BERICHT.md)
- [F02-Architektur](docs/F02-ARCHITEKTUR.md)
- [Integrationsbericht](docs/INTEGRATION.md)

- AGENTS.md: dauerhafte Regeln
- CODEX-STARTAUFTRAG.txt: erster Auftrag F00
- docs/ARCHITEKTUR.md: Inventar und Entscheidungspunkte
- docs/ROADMAP.md: Entwicklungsphasen und Akzeptanzkriterien
- docs/ABNAHME.md: historische und offene Prüfpunkte
- docs/TESTPLAN.md: Regression, Sicherheit, Live-Abnahme
- docs/Uebergabe-Testbericht.txt: erneuter Test/Cross-Build
- docs/Original-*: Originaldokumentation

Keine produktiven Profile oder Spielmoddateien sind enthalten. Original-ZIPs befinden sich außerhalb des Projektstamms. Keine neue Release-Freigabe.


## F03 · NightCrow Conan Mod Suite

[Prüfanleitung und Grenzen](docs/F03-BERICHT.md) für den separaten WPF-Launcher. Nach ./scripts/Compare.ps1 und ./scripts/Publish-Launcher.ps1 den gesamten Ordner build/Launcher verwenden. Mit NightCrow.ConanModSuite.exe --offline ohne Workshop-Netzwerk starten. Der normale Start liest lokale Bibliotheken und fragt öffentliche Workshop-Daten automatisch ab. F04 bleibt gesperrt.


## F04 · Profilwerkzeuge

[Prüfanleitung](docs/F04-BERICHT.md) für Profilvergleich, Importvorschau, lokale Workshop-ID-Liste, Export und Originalkopie. Der aktuelle Launcher-Build liegt nach ./scripts/Publish-Launcher.ps1 unter build/Launcher-F04. Der F03-Abschnitt beschreibt den vorherigen Stand.


## F05 · Workshop und Server

[Abnahmeanleitung](docs/F05-BERICHT.md) für den aktuellen Launcher in build/Launcher-F05. Unter Profilwerkzeuge → Workshop / Server eine öffentliche Kollektion oder eine bestätigte Serverliste prüfen. Nur eindeutig zugeordnete Einträge lassen sich als Profil B bestätigen. Die Abschnitte F03 und F04 beschreiben frühere Prüfstände.


## F06 · Diagnose und Hinweise

[Prüfanleitung](docs/F06-BERICHT.md) für den aktuellen Launcher in build/Launcher-F06. Diagnose unten rechts öffnet die lokale Log-, Regel-, Zeit- und SHA-256-Prüfung. Für die Beispiele im Offline-Modus starten. Die vorherigen Abschnitte beschreiben frühere Prüfstände.


## F07 · Spiel und Modliste

[Prüfanleitung und Rückfall](docs/F07-BERICHT.md) für build/Launcher-F07. Spiel & Modliste unten rechts öffnet die Vorschau. Die bestätigte Anwendung schreibt jetzt die echte Modliste. Die Simulation mit den eingebauten Testprofilen bleibt schreibgeschützt. Für den ersten Start eine Profilkopie verwenden. Alle vorherigen Abschnitte beschreiben frühere Prüfstände.
