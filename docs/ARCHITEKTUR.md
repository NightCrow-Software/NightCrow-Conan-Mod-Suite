# Bestand und Zielarchitektur

## Tatsächlicher Stand 1.2
| Datei | Aufgabe |
|---|---|
| core.go | Mod/Profile/Store, Steam-Bibliotheks-/Spielerkennung, Scan, Import, Auflösung, Backup, modlist-Schreiben |
| core_test.go | 5 Kernlogiktests |
| main_windows.go | Native Win32-GUI, Registry, Steam-Start, Prozessprüfung, Profil- und Dateiaktionen |
| launcher_windows.go | Erweiterte UI, Workshop-Abruf/Cache, Bilder, Filter, Drag-and-drop, Layout |
| workshop.go | HTTP-Metadaten, Bildprüfung/Download, Settings, Sortierung |
| workshop_test.go | 6 Tests für Workshop/Sortierung/Bilder/Settings |

Steam-App-ID 440900 ist im Bestand fest codiert. Vor Erweiterung für Enhanced live verifizieren; sie wurde in 1.0 praktisch genutzt. Steam-Bibliotheken werden aus Registry, Standardpfaden und libraryfolders.vdf ermittelt; appmanifest_440900.acf unterstützt Spielpfaderkennung. Workshop-PAKs liegen in steamapps/workshop/content/440900/<ID>/; lokale PAKs unter ConanSandbox/Mods. Ziel ist ConanSandbox/Mods/modlist.txt, Zeilen mit `*` und absoluten auf diesem Rechner aufgelösten PAK-Pfaden in Reihenfolge, CRLF. Start über steam://run/440900 bei eindeutigem Ziel.

### Persistenz
- Profiles.json: `{"version":1,"profiles":[{"name":"Testprofil","mods":[{"workshop_id":"123456","pak":"First.pak"},{"pak":"Local.pak","local":true}]}]}` (synthetische Beispiele, keine realen IDs/Dateien).
- LauncherSettings.json: last_profile; WorkshopCache.json: Metadaten nach ID; WorkshopPreviews/<ID>.img; ProfileImages/<hash>.img; Backups/modlist-<Zeit>.txt.
- Lokale PAKs müssen auf jedem Zielrechner vorhanden sein; Steam muss Workshop-Mods vorher herunterladen. Keine PAKs in Profilen mitliefern.

### Workshop
POST an https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/ in Batches zu 50 IDs, Timeout; Titel, preview_url, time_updated und consumer_app_id. Kein Login/API-Key. Vorschau per HTTPS mit Host-Allowlist, Größen- und Bildvalidierung. Der bestehende Abruf ist manuell; Vorschauen nach Auswahl. HTTP-Tests sind simuliert. Workshop-Aktualisierungszeit ist nicht lokale Version. Keine pauschale Konflikterkennung.

## F00 zu untersuchende Risiken (Hypothesen, keine bestätigten Fehler)
- `scan` dedupliziert gleichartige IDs/PAKs über Bibliotheken: prüfen, ob physische Duplikate übersehen werden.
- `loadStore` validiert Einträge; prüfen, ob doppelte Mods in externen Profilen erkannt werden.
- `atomicWrite` nutzt os.Rename: Windows-Ersetzen, Locking, Fehler-/Rollback-Verhalten praktisch testen. Kein unbelegtes Atomizitätsversprechen für alle Dateisysteme.
- Prozessprüfung ist bereits vorhanden, sogar zweimal vor Apply; mögliche Race Conditions und Namensvarianten testen.
- Cache-Lesefehler, Teilantworten, nicht verfügbare Vorschau und fehlende Statusdetails reproduzieren; Screenshot zeigt Offline/Cache, kein nachgewiesener Abruffehler.
- Pfade, Symlinks/Junctions, manipulierte VDF, Read-only-Ordner, mehrdeutige Installationen, DPI, Tastaturbedienung und lange Listen testen.

## Zielstruktur (frameworkneutral)
UI/Presentation → Use Cases (Profile, Library, Apply, Compare, Diagnose) → Domain (ModIdentity, Profile, Validation, Order) → Adapter (Steam Discovery, Workshop, File System, Process, Launch). Separate Test-Fixtures; keine UI-Abhängigkeit in Domain. Metadaten von Modidentität trennen; explizite Vertrauensstufen für Empfehlungen. Keine automatische Änderung der Load Order.

## Architekturentscheidung (offen)
Go/Win32: geringster Migrationsaufwand, portable EXE bewährt, höhere UI-Handarbeit. Go + moderne UI: geringere Kernmigration, Framework-/Lizenz-/Runtime-Kosten prüfen. C#/.NET/WPF: Windows-native Gestaltung, MVVM und UI-Testing möglich, Kernlogik müsste portiert werden; self-contained x64, gegebenenfalls Single-File mit Extraktionsverhalten testen. Keine Framework-Entscheidung vor F00-Bericht und Freigabe.
