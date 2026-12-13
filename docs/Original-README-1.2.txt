NIGHTCROW – CONAN MOD MANAGER 1.2 – LAUNCHER EDITION
Portable Funktionstestversion | 13.12.2026 | Windows x64 / Steam

START
1. ZIP in einen beschreibbaren Ordner oder auf einen USB-Stick entpacken.
2. Conan Exiles und ggf. den Funcom Launcher vollständig beenden.
3. NightCrow-Conan-Mod-Manager.exe starten. Keine Installation oder Adminrechte nötig,
   sofern das Spielverzeichnis für den Benutzer beschreibbar ist.
4. Steam/Conan werden automatisch gesucht. Falls nötig: Spielordner auswählen
   (den Ordner, der ConanSandbox enthält), dann Neu scannen.
5. Installierte PAKs links auswählen, Hinzufügen oder Doppelklick.
   Rechts die exakte Server-Ladereihenfolge einstellen (oben zuerst).
6. Profilname links in der Seitenleiste eingeben und Speichern. Profile später per Laden auswählen.
7. Anwenden & Spielen schreibt die Liste und öffnet Steam. Bei nicht eindeutigem
   Steam-Startziel bitte Conan selbst über Steam starten. Steam kann Startoptionen zeigen.

IMPORT UND PORTABILITÄT
- Aktuelle Liste importieren übernimmt die clientseitige modlist.txt.
- Import TXT übernimmt beispielsweise modlist.txt oder servermodlist.txt eines Servers,
  wenn dort PAK-Pfade stehen. Unterstützt absolute Workshop-Pfade, ID/PAK und
  eindeutige PAK-Dateinamen. Eine reine Liste von Workshop-IDs genügt nicht.
- Profiles.json wird neben der EXE gespeichert und muss beim Umzug mitgenommen werden.
  Workshop-IDs und relative PAK-Namen werden auf dem Zielrechner neu aufgelöst.
- Lokale Nicht-Workshop-Mods müssen auf dem anderen Rechner unter ConanSandbox/Mods
  vorhanden sein. Mods werden nicht mitkopiert. Steam muss sie zuvor herunterladen.
- Workshop öffnen zeigt den gewählten Artikel oder die Workshop-Übersicht.
- Fehlende/mehrdeutige/leere Dateien verhindern das Anwenden. Kein Download-Automatismus.
- Liste leeren und als Profil Vanilla speichern ist möglich. Niemals einen modded
  Singleplayer-Spielstand ohne seine erforderlichen Mods laden.

SICHERHEIT
- Ziel: <Spielordner>/ConanSandbox/Mods/modlist.txt; keine Änderung an Spielständen,
  Spiel-EXEs, Serverdateien, Steam-Abos oder Anti-Cheat-Einstellungen.
- Die vorhandene modlist.txt wird vor jeder Änderung bytegenau unter Backups gesichert.
- Wiederherstellen: Backup-Datei über TXT importieren öffnen, prüfen und erneut anwenden.
  Ein bytegenaues manuelles Zurückkopieren ist auf demselben Rechner bei beendetem Spiel
  ebenfalls möglich. Wenn ursprünglich keine Liste existierte, gibt es kein Alt-Backup.
- Keine Garantie gegen Neustarts bei abweichenden Modversionen, Serverupdates,
  fehlenden Abhängigkeiten oder inkompatiblen Legacy-Mods. Die App prüft keine
  Enhanced-Kompatibilität, Versionsgleichheit oder Modkonflikte. Modnamen stammen nach Abruf aus Steam; ohne Titel bleibt der PAK-Name sichtbar.
- Die EXE ist nicht digital signiert; Windows SmartScreen kann einen Hinweis anzeigen.
  Quelle liegt bei. Nicht unbekannte Warnungen pauschal deaktivieren.

NEU IN 1.2
- Modernisierte, vergrößerbare Dark-Bronze-Oberfläche mit stilisiertem Raben,
  dunklen eigenen Listenzeilen, Moddetails und Statusübersicht. Native Windows-
  Scrollbalken/Comboboxen können je nach Windows-Version heller dargestellt werden.
- Die Modbibliothek lässt sich nach Titel, PAK oder ID durchsuchen und nach
  aktiven/inaktiven Mods filtern. Die Load Order zeigt fehlende Dateien an.
- Drag-and-drop in der rechten Liste: Mod anklicken und auf eine sichtbare
  Zielzeile ziehen. Alternativ Nach oben/Nach unten verwenden. Die Reihenfolge
  wird erst beim Anwenden auf die modlist.txt übertragen.
- Workshop-Daten laden ruft die öffentlichen Titel und Vorschau-URLs über
  Steam (GetPublishedFileDetails) ab. Übertragen werden nur Workshop-IDs;
  kein Steam-Login, API-Key, Profilname oder lokale Dateipfade. Bei Auswahl einer
  Mod wird ihr Vorschaubild, falls verfügbar, von einem erlaubten Steam-CDN geladen.
  Der Abruf erfolgt erst nach Klick auf den Button. Offline und bei nicht
  verfügbaren Artikeln bleibt die PAK-Anzeige bzw. der vorhandene Cache nutzbar.
- Moddetails zeigen PAK, Workshop-ID und bei Verfügbarkeit das Datum der letzten
  Workshop-Aktualisierung (kein Nachweis der lokal installierten Version).
- Profilbild: Profil laden/speichern, dann PNG/JPG wählen. Die Datei wird in
  ProfileImages kopiert; Originalpfad nicht benötigt. Entfernen setzt die Anzeige zurück.
- Zuletzt geladenes/gespeichertes Profil wird beim Start ausgewählt und in den
  Editor übernommen, aber niemals automatisch auf Conan angewendet.
- Profiles.json bleibt im unveränderten Format. LauncherSettings.json,
  WorkshopCache.json, WorkshopPreviews/ und ProfileImages/ sind neue optionale
  portable Dateien. Zum Umzug den gesamten Anwendungsordner kopieren.
- Workshop-Informationen sind rein informativ; die ID und PAK-Datei bestimmen
  weiterhin die tatsächliche Modauflösung.

TESTSTATUS
Windows-x64-GUI erfolgreich mit Go 1.23.2 cross-kompiliert; 11 automatisierte
Tests unter Linux bestanden: 5 unveränderte Kernlogik-Tests (Portabilität, Backup,
Vanilla/fehlende Mods, Importvalidierung, Steam-Suche, Mehrdeutigkeit) und 6 neue
Tests (simulierter Workshop-Abruf/HTTP-Fehler, Reihenfolgenverschiebung,
Bildvalidierung und portable Profilbildpfade, erlaubte Vorschau-URLs,
Settings/Workshop-IDs). Kein echter Steam-Web-API-Abruf im Test. Windows-GUI,
Drag-and-drop-Ereignisse, Dateiauswahldialog, Steam-Start und Conan konnten hier
nicht live geprüft werden. Version 1.2 bleibt eine Testversion. 1.0 wurde vom
Anwender vollständig abgenommen. Die EXE ist nicht digital signiert.

UPDATE VON 1.0 / 1.1
Alte EXE sichern. Bei geschlossener Anwendung neue EXE in denselben Ordner
kopieren. Profiles.json und Backups unverändert behalten. Für Rollback alte EXE
wiederherstellen; die neuen optionalen Dateien werden von 1.1 nicht verwendet.

QUELLCODE
Unter Source/ liegen alle Go-Dateien ohne externe Bibliotheken.
Windows-Build aus Source/ mit installiertem Go:
  go build -ldflags="-s -w -H=windowsgui" -o NightCrow-Conan-Mod-Manager.exe core.go workshop.go main_windows.go launcher_windows.go
Automatisierte Tests:
  go test -v core.go workshop.go core_test.go workshop_test.go
Steam API: https://partner.steamgames.com/doc/webapi/ISteamRemoteStorage#GetPublishedFileDetails
