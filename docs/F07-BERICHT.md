# NightCrow Conan Mod Suite · F07 · Prüfung vor dem Release Candidate

13.12.2026 · Issue #7 · High · Windows 11 x64 · interner unsignierter Prüfbuild

## Vor dem ersten Start

Den gesamten Ordner separat entpacken und in einem beschreibbaren Verzeichnis belassen. Go-Referenz und bisherige Profile separat sichern. Für die portable profilübergreifende Auswahl eine Kopie der vollständigen Profiles.json neben NightCrow.ConanModSuite.exe legen. Die bisherige Datei wird nicht ersetzt. Für einen netzfreien Einstieg in PowerShell im entpackten Ordner starten

    .\NightCrow.ConanModSuite.exe --offline

Der reguläre Start kann Workshop-Metadaten aktualisieren. Der Launcher wendet beim Start keine Modliste an. Bei einer neben der EXE liegenden Profiles.json merkt er sich die gewählte Profilbezeichnung als Hash in NightCrowData/last-profile.bin. Fehlende Zuordnung führt zum ersten Profil. Immer die sichtbare Auswahl prüfen.

## Praktische Abnahme auf zwei Windows-Rechnern · offen

Auf beiden Rechnern denselben vollständigen Build verwenden. Rechner A und B, Windows-Version, Skalierung, Ergebnis und Abweichungen ohne Benutzernamen oder Pfade getrennt festhalten. Kein produktiver Test durch die Automatisierung. Je Schritt bestanden, nicht bestanden oder nicht ausgeführt vermerken.

1. Testprofile laden und unten rechts Spiel & Modliste öffnen. Die Simulation zeigt die Reihenfolge. Schreiben und Steam-Start sind gesperrt. Fenster, Tastatur und Skalierung 100–200 % prüfen.
2. Eigene Profilkopie mit Strg+O öffnen. Reihenfolge einschließlich mehrerer PAKs derselben ID gegen Go prüfen. Profilwechsel und Neustart ohne Anwendung prüfen. Offline-Cache und automatische Workshop-Aktualisierung testen.
3. Conan schließen. Vor dem ersten Schreibtest eine unabhängige Kopie der bisherigen modlist.txt anlegen und ihren SHA-256-Wert festhalten. Bei fehlender Vorgängerdatei gibt es keine Sicherung. Spiel & Modliste zeigt den Zielordner. Bei Bedarf Spielordner mit ConanSandbox wählen oder einen zusätzlichen Workshop-Ordner 440900 ergänzen. Neu scannen setzt manuelle Pfade zurück.
4. Aktuelle Liste liest die modlist.txt des Spiels. TXT importieren unterstützt UTF-8-Listen mit PAK-Pfaden, ID/PAK oder eindeutigen PAK-Namen. Profil prüfen verwendet den aktuellen Entwurf einschließlich ungespeicherter Verschiebungen. Die Vorschau zeigt die aufgelösten Einträge. Pfade sind per Maus über der Zeile sichtbar. Vor Bestätigung darf sich keine Modliste ändern.
5. Als Profil speichert die Vorschau als neue v1-Datei. Leeres Profil legt eine neue Ablage zum Zusammenstellen einer Liste an. Name links unten eingeben. Keine existierende Profilablage wird überschrieben. Für den Umzug nur Profile und die Anwendung mitnehmen. Absolute Spielpfade werden beim Anwenden neu aufgelöst.
6. Nur anwenden ändert nach Zustimmung ConanSandbox/Mods/modlist.txt. Die Sicherung unter Backups neben der EXE muss bytegleich zur vorherigen Datei sein. Bei Backupfehler, geänderter Liste, unklarem Prozessstatus oder ungültigen PAKs darf kein Start erfolgen. Ein fehlgeschlagener Start nach erfolgreichem Schreiben lässt die neue Liste bestehen.
7. Sicherung wählen, Vorschau prüfen und Nur anwenden bestätigen. Eine kompatible Sicherung mit unveränderten absoluten Pfaden wird bytegenau zurückgeschrieben. Die zuvor aktive Liste wird wiederum gesichert. Bei geänderten Pfaden oder fremdem Format stattdessen TXT importieren und neu prüfen. Das ist eine neue Auflösung und keine bytegleiche Wiederherstellung.
8. Vanilla nur mit eigenem sicheren Teststand prüfen. Es entsteht eine leere Liste. Keine modifizierten Spielstände ohne ihre erforderlichen Mods laden. Anschließend wiederherstellen.
9. Anwenden & Spielen nur für eine eindeutig erkannte Installation und erst nach vollständiger Kontrolle bestätigen. Der Launcher fordert Steam für Conan an. Die Meldung bestätigt keinen erfolgreichen Serverbeitritt. Bei unklarem Steam-Ziel bleibt die Schaltfläche gesperrt. Abgleich mit der Serverliste und echter Beitritt sind manuell zu prüfen.
10. Auf Rechner B mit abweichenden Steam-Pfaden vom USB-Ordner wiederholen. Keine Sicherung mit fremden absoluten Pfaden direkt übernehmen. Die Verzeichnisse Backups und NightCrowData sowie private Profile niemals in ein Verteilungspaket aufnehmen.

## Rückfall und Grenzen

Conan beenden. Letzte passende Sicherung wie oben prüfen und wiederherstellen. Bei inkompatiblem Format die unabhängig gesicherte Originaldatei zum Rückfall verwenden. Die letzte abgenommene Go-Version bleibt separat erhalten. Keine stille Installation oder Änderung an Servern, Spielständen, Steam-Abos, Manifesten oder Schutzprogrammen.

Ein nicht kooperierendes Fremdprogramm kann trotz erneuter Prüfung im kurzen Zeitraum vor dem Austausch starten oder schreiben. Während des Vorgangs weder Conan noch andere Modmanager parallel starten. Gesperrte Pfade, Verknüpfungen, fehlerhafte Bibliotheken und nicht unterstützte Dateisysteme können die Anwendung verhindern. Die Verfügbarkeit von PAKs garantiert keine Inhalts- oder Versionsgleichheit.

## Technische Nachweise

Branch codex/f07-rc auf F06. Migration/Adapters/Game und Replacement prüfen Ziel, Identität, Prozessstatus, Sperren, Backup und Austausch. Migration/Launcher/Play, Discovery, Shell und App verbinden den Dialog mit dem Entwurf und der Steam-Erkennung. Migration/Tests/GameTests und Program prüfen ausschließlich synthetische Verzeichnisse und simulierte Startanforderungen. Projektdateien, Buildskript, Windows-Workflow, Roadmap, README und AGENTS fortgeschrieben. Keine neue externe Abhängigkeit.

    ./scripts/Test.ps1
    ./scripts/Compare.ps1
    ./scripts/Publish-Launcher.ps1
    & ./build/Launcher-F07/NightCrow.ConanModSuite.exe --self-test | Out-Null
    $LASTEXITCODE

Lokale Go-Tests bestanden, optionaler öffentlicher Workshop-Test übersprungen. 15 Paritätsfälle, fünf Go-Rücklesefälle, vier F04-Exportprofile sowie die bisherigen Regressionen bestanden. Geprüft wurden auch fehlende, leere und mehrdeutige PAKs, externe Änderungen, gesperrte Sicherung, Prozesswechsel, Schreibsperre, Erstanlage, Vanilla-Bestätigung, Wiederherstellung mit LF-Zeilenenden und Startfehler. Ein fehlerhaft maskiertes Testmanifest im ersten Selbsttest wurde berichtigt. Gültige und unzulässige Installationsordner im synthetischen Manifest werden nun getrennt geprüft.

Die F06-Windows-CI ist grün. F07-CI und privates Artefakt separat prüfen. Praktische Freigabe auf zwei Rechnern, Merge, erfolgreicher main-Build und Freigabe zum Entwurfsrelease stehen aus. Kein veröffentlichter RC, kein Stable-Release. Vor F08 anhalten.
