# NightCrow Conan Mod Suite · F04 · Profilwerkzeuge

13.12.2026 · Issue #4 · High · Windows 11 x64 · interner, unsignierter Prüfbuild

Den gesamten Ordner separat entpacken. NightCrow.ConanModSuite.exe starten. Für den vollständig lokalen Test in PowerShell im entpackten Ordner ausführen

    .\NightCrow.ConanModSuite.exe --offline

Der normale Launcher-Start behält die automatische öffentliche Steam-Abfrage aus F03 bei. Die Profilwerkzeuge selbst arbeiten lokal. Keine Spielanwendung, Abos oder stillen Profiländerungen.

## Praktische Abnahme noch offen

1. Testprofile laden und links Profilwerkzeuge öffnen. A ist die Ausgangsliste, B das Ziel. Bei 01 gegen 02 sind vier Positionen verschoben, eine bleibt gleich. Gegen das leere Profil 03 sind fünf entfernt. Beim umgekehrten Vergleich sind fünf hinzugefügt.
2. Positionen gelten absolut. Eine Einfügung kann daher mehrere Folgepositionen verschieben. Gleiche Workshop-ID mit verschiedenen PAK-Pfaden bleibt getrennt. Fehlt bezieht sich auf den gewählten Scanbereich. Ohne Scan oder bei Scanfehlern erscheint Ungeprüft.
3. Im Launcher eine Reihenfolge verändern, die Werkzeuge erneut öffnen und das Original A mit Entwurf B vergleichen. B exportieren speichert nur B als vollständige v1-Ablage. Die Datei unter neuem Namen in einem eigenen Testordner speichern, dann im Launcher mit Strg+O öffnen und mit Go vergleichen.
4. Eine Profilkopie im Launcher öffnen. Unter Profilwerkzeuge mit JSON importieren eine zweite Ablage oder ein Einzelprofil mit name und mods auswählen. Bei mehreren Profilen rechts B wählen. Für Alle + B als Kopie einen neuen Namen vergeben. Erwartet wird eine neue Ablage mit sämtlichen ursprünglichen Profilen und genau einem zusätzlichen Profil. Dateien mit doppelten Namen oder ungültigen Pfaden werden abgewiesen. Der Import wird nur in der Vorschau gehalten. Schließen verwirft die Auswahl.
5. Original sichern erzeugt die bytegenaue Kopie der beim Öffnen im Launcher eingelesenen Ablage. Das schließt spätere Entwürfe und den Import rechts aus. Mit Get-FileHash prüfen. Ein erneuter Export auf denselben Dateinamen muss scheitern und die Prüfsumme unverändert lassen.
6. Im Feld IDs etwa 900001, 900002 eingeben und Sammlung ansehen wählen. Eine ID kann mehrere lokale PAKs ergeben. Ohne Scan bleibt die Verfügbarkeit ungeprüft. Profile vergleichen führt zurück. Der Abruf einer Steam-Kollektion per URL und die Übernahme gehören zu F05.

## Grenzen und Rückfall

Nur neue JSON-Dateien bis 16 MiB. Vor dem Verschieben aus der temporären Datei werden Inhalt und Lesbarkeit geprüft. Exportierte Namen und Modlisten sind private Daten. Nicht in Git einchecken. Exporte der Testprofile außerhalb des mitgelieferten Beispielpfads wie normale Profile behandeln und offline öffnen. Der Launcher überschreibt keine vorhandenen Profile. Zum Rückfall F04 schließen und den getrennten F03-Ordner bzw. die Go-Referenz mit der unveränderten Originaldatei verwenden.

## Technische Prüfung

Branch codex/f04-profile auf F03. Domain/Comparison und Adapters/Exchange unter Migration kapseln Vergleich und Dateiaustausch. Launcher/ToolsWindow, Shell und App binden den Dialog und den Selbsttest ein. Migration/Tests, Source/parity_test.go und scripts/Compare.ps1 prüfen Rücklesen, Vergleich und Schutz vor Überschreiben. Der produktive Go-Code bleibt unverändert. Buildskript, Windows-Workflow, Roadmap, README und AGENTS sind angepasst.

    ./scripts/Compare.ps1
    ./scripts/Publish-Launcher.ps1
    & ./build/Launcher-F04/NightCrow.ConanModSuite.exe --self-test | Out-Null
    $LASTEXITCODE

Soll und lokales Ergebnis stimmen überein. Alle vier Go-Testprofile mit 5, 5, 0 und 74 Einträgen wurden nach F04-Export in Go identisch gelesen. 15 Paritätsfälle, fünf bisherige Rücklesefälle, Vergleich, Mehrfach-PAKs, Sammlungsvorschau, Einzelimport, ungültiger Pfad, Überschreibschutz und Originalkopie bestanden. Der WPF-Selbsttest prüft zusätzlich den Vergleich und beide Exportzusammenstellungen. Keine praktische Freigabe aus automatisierten Tests ableiten. Windows-CI für F04 separat ausstehend. Vor F05 anhalten.
