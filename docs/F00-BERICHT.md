# F00 – Bestandsaufnahme der NightCrow Conan Mod Suite

13.12.2026 · Prüfung durch Codex · Ausgangsstand 1.2 Launcher Edition · Abnahme durch die Projektleitung offen

## Umfang und Herkunft

Im geöffneten Ordner lag nur ein lokales Git-Verzeichnis (master ohne Commit). Aus der angegebenen Übergabe wurde ausschließlich Projekt/ direkt in den Arbeitsbaum entpackt. ZIP-SHA256 `12C1EC3B16D1C988784EB4CAD621258432CA87BB60373FD6F2B8C785452BE7E9`. Alle neun Einträge von SHA256SUMS.txt stimmen (sechs Quellen auch auf Platte, drei eingebettete Rückfall-ZIPs). Das prüft Konsistenz, keine Signatur. 19 unveränderte Projektdateien übernommen, einzige eigene Projektdatei ist dieser Bericht. Kein Staging, Commit, Push, neues Repository oder Release.

AGENTS.md, README, Startauftrag, START-HIER, sieben Dokumente, beide Skripte, Ignore-Regeln und alle sechs Projektquellen geprüft. Die lesende GitHub-Suche in NightCrow-Software ergab keinen zugänglichen Developer Hub. Maßstab sind die Paketregeln. Damals blieb der zentrale Abgleich offen. Der Developer Hub wurde später im Server-Control-Center gefunden. 1.0 ist laut Anwenderprotokoll mit 11/11 praktischen Punkten die Rückfallversion. 1.1 und 1.2 haben Teilnachweise per Screenshot. Die historischen Linux-Tests und der Cross-Build zählen getrennt.

## Datenfluss und Schutzmaßnahmen

- Go-Standardbibliothek, kein go.mod und keine Fremdpakete. main_windows.go bindet Win32 über syscall und unsafe ein. Registry und Standardordner führen zu libraryfolders.vdf und appmanifest_440900.acf. core.go sucht Spiel, Workshop unter steamapps/workshop/content/440900/&lt;ID&gt; und lokale Dateien unter ConanSandbox/Mods.
- Profiles.json v1 neben der EXE enthält benannte, geordnete Modlisten. Identität ist workshop_id als Zeichenfolge plus relativer pak oder local=true plus pak. Slash und Großschreibung werden beim Vergleich normalisiert. Mehrere PAKs je ID bleiben grundsätzlich getrennt. TXT-Import unterstützt UTF-8 sowie UTF-16 mit BOM, Kommentare und eindeutige Dateinamen. Das letzte Profil wird nur in den Editor geladen.
- Anwenden verlangt Bestätigung, bei leerer Liste mit Vanilla-Warnung. Zwei Prozessprüfungen brechen auch bei Fehler ab. Auflösung prüft Existenz und Größe. Vorhandene Originalbytes gehen vor dem Ersetzen nach Backups/modlist-&lt;Zeit&gt;.txt. Lesefehler außer fehlender Datei und Backupfehler stoppen. Ausgabe in ConanSandbox/Mods/modlist.txt mit Stern, aufgelöstem Pfad und CRLF. Steam-Start über steam://run/440900 nur bei eindeutig passender Installation.
- launcher_windows.go verwaltet Suche, Filter, Drag-and-drop, Bilder und Ergebnisse über Channels und UI-Timer. LauncherSettings.json enthält last_profile, ProfileImages nutzt SHA-256 des normalisierten Namens. Ein Hash anonymisiert den Bildinhalt nicht.

## Risiken nach Priorität

Statische Befunde mit synthetischen Prüffällen. Keine beobachteten Schäden auf echten Systemen. High blockiert die Freigabe. Kein akuter produktiver Vorfall belegt.

| Priorität | Befund und nachvollziehbare Prüfung | Erwartung |
|---|---|---|
| High | core.scan verwirft den zweiten Treffer für dieselbe ID und denselben relativen Pfad. Zwei Bibliotheken mit 123/A.pak und verschiedenen Bytes, Reihenfolge umkehren. TestAmbiguous deckt verschiedene IDs ab. | Dieselbe physische Datei nur einmal zählen, verschiedene Kandidaten als mehrdeutig sperren. |
| High | loadStore und applyList prüfen doppelte Mods nicht durchgängig. resolve kann alt/A.pak bei gleicher ID auf neu/A.pak abbilden. Zwei Einträge können auf dieselbe Datei zeigen. | Vor Schreiben Identitäten und endgültige Ziele prüfen. Ersatzpfad bestätigen lassen. Mehrere verschiedene PAKs derselben ID erhalten. |
| High | apply prüft das Steam-Ziel erst nach applyList. Zwei Installationen und manuell gewähltes Ziel können bereits zur Änderung führen, bevor der Start abgelehnt wird. isGame akzeptiert schon einen Content-Ordner. | Bei Anwenden & Spielen vor jeder Änderung Eindeutigkeit prüfen. Separates Anwenden erfordert ein validiertes Ziel. |
| High | validPak sperrt u. a. Doppelpunkt und .., aber Manifestpfad, manuelle relative Wurzeln und Junctions sind nicht abschließend eingegrenzt. Stat prüft keine tatsächliche Lesbarkeit. Scanfehler werden übersprungen. | Manipuliertes installdir, umgeleitetes Mods-Verzeichnis, gesperrte Datei und unvollständigen Scan isoliert testen und bei Unsicherheit abbrechen. |
| High | Zwischen zweiter Prozessprüfung und Rename liegen Auflösung und Backup. Parallele Instanzen oder externe Änderungen können sich überholen. atomicWrite nutzt Tempdatei, Sync, Close, Rename ohne Transaktionssperre. | Prozessstatus und Zielzustand unmittelbar vor Austausch erneut prüfen, konkurrierende Schreiber sperren. Windows-Sperren, USB, Schreibschutz, Backupfehler und Abbruch testen. Keine pauschale Atomizitätsgarantie. |
| High | Fehlerhafte Profile sperren Speichern und Löschen. Allerdings startet loadStore mit Version 1, sodass {} oder null ohne explizites Schema akzeptiert werden können. Unbekannte Felder gehen beim Neuaufbau verloren. | Vor Speichern Struktur prüfen, Original sichern, unklare Daten unverändert lassen. |
| Medium | resize arbeitet mit Pixelwerten, Mindestfenster 1000 × 775, keine erkennbare DPI-Neuberechnung. drawList ruft resolve samt Stat auf, paintImage skaliert pro Zeichnung. | 100/125/150/200 %, Monitorwechsel, kleine Displays, Tastatur, lange Titel, 67+ Einträge und langsames USB-Laufwerk prüfen. Dateizugriffe aus dem Zeichnen entfernen. |

## Workshop und Datenschutz

[Steam](https://store.steampowered.com/app/440900/) führt Enhanced unter 440900. [Valve](https://partner.steamgames.com/doc/webapi/ISteamRemoteStorage#GetPublishedFileDetails) dokumentiert POST, itemcount und publishedfileids. Kein Live-POST und kein CDN-Test. Die konkrete Antwortform ist nur durch Code und Mock belegt.

1. Offline / Cache ist der Anfangstext. Erst der Button startet den Abruf. workshopIDs dedupliziert installierte und aktive IDs, akzeptiert aber auch 0, führende Nullen und beliebig lange Ziffernfolgen. Positive uint64-Werte und kanonische Darstellung prüfen, alte Profildaten dabei nicht still ändern.
2. workshop.go sendet bis zu 50 IDs pro Anfrage, 15 s je Batch, 16 MiB Leselimit. Erwartet wird response.publishedfiledetails mit publishedfileid als String, result=1, Titel und numerischer consumer_app_id 440900 oder 0. Auch ein fehlendes App-Feld wird zu 0. Nur angefragte IDs gelangen in das Ergebnis. Fehlende App-Zuordnung separat behandeln. time_updated belegt keine lokal installierte Version.
3. Bei Fehler bleiben frühere Batches erhalten, spätere entfallen. Fehlende Einzelantworten oder ein leeres Objekt können ohne Fehlermeldung zu null Treffern führen. processResults mischt Treffer in WorkshopCache.json. readAux ignoriert JSON-Fehler, beschädigte Daten können später überschrieben werden. Status sollte angefragt, frisch, aus Cache und ungeklärt getrennt zählen. 403, 429, 503, Timeout und ungültige Antworten unterscheiden.
4. online wird schon beim Klick gesetzt. Danach können auch bei fehlgeschlagenem Abruf Bilder aus Cache-URLs geladen werden. Bis vier parallele Abrufe, HTTPS mit Steam-Hostliste, maximal vier Weiterleitungen, 12 s, 12 MiB, 20 Megapixel, PNG/JPEG. WorkshopPreviews/&lt;ID&gt;.img bleibt bei geänderter URL potenziell veraltet. Fehler werden verworfen. Metadatenclient hat keine entsprechende Redirect-Hostprüfung. Zielhosts begrenzen, Bildfehler anzeigen und Cache an URL oder Aktualisierungszeit binden.
5. Im Formular stehen IDs, keine Profilnamen, Zugangsdaten oder lokalen Pfade. IDs können Modpräferenzen offenlegen. Externe Dienste sehen Verbindungsdaten. Kein Telemetriecode gefunden. Backups enthalten absolute Pfade, Bilder können Metadaten enthalten. Ignore-Regeln decken die üblichen Laufzeitdaten ab. Vor Git-Übernahme zusätzlich manuell prüfen. Keine echten Profile, Logs, Screenshots oder Bildbestände übernehmen.

## Windows-Nachweis

Windows NT 10.0.26300 AMD64, PowerShell 7.6.9, Git 2.55.0.windows.5. WindowsDesktop-Runtimes 6/8/9/10 vorhanden, dotnet --list-sdks leer. Get-Command go und Suche nach go.exe ohne Treffer. Beide Skripte stoppten zunächst mit „Go wurde nicht gefunden“. Nach Freigabe temporär Go 1.23.2 aus dem [offiziellen Archiv](https://go.dev/dl/) genutzt. Keine dauerhafte Installation. Für Releases unterstützte Toolchain separat festlegen.

PowerShell ab Projektstamm in neuer Sitzung mit frischem temporärem Verzeichnis. SHA256 aus https://go.dev/dl/?mode=json&include=all.

```powershell
$ErrorActionPreference='Stop'
$d=Join-Path $env:TEMP 'NC-F00-01a26ee6'
New-Item -ItemType Directory $d | Out-Null
curl.exe -fsSL --retry 2 https://go.dev/dl/go1.23.2.windows-amd64.zip -o "$d/go.zip"
if ((Get-FileHash "$d/go.zip").Hash -ne 'bc28fe3002cd65cec65d0e4f6000584dacb8c71bfaff8801dfb532855ca42513') {throw 'Hash'}
tar -xf "$d/go.zip" -C $d
foreach ($p in 'test','compile') {
    New-Item -ItemType Directory "$d/$p" | Out-Null
    Copy-Item Source,scripts "$d/$p" -Recurse
}
$env:PATH="$d/go/bin;"+$env:PATH
$env:GOTOOLCHAIN='local'
$env:GOCACHE="$d/cache"
$env:GOPROXY='off'
$env:GOTELEMETRY='off'
$env:TEMP="$d/test"
$env:TMP=$env:TEMP
go version
& "$d/test/scripts/Test.ps1"
& "$d/compile/scripts/Build.ps1"
& "$d/compile/scripts/Build.ps1"
```

- go1.23.2 windows/amd64. Test.ps1 führt `go test -count=1 -v core.go workshop.go core_test.go workshop_test.go` aus. **11/11 PASS**, 0,375 s. Portable, BackupAndMissing, RejectInvalid, Discovery, Ambiguous, WorkshopMetadata, WorkshopError, MoveOrder, ProfilePicture, PreviewURLs, SettingsAndIDs. Temporäre Fixtures und lokaler HTTP-Mock, keine Windows-UI im Testsatz.
- Build.ps1 setzt GOOS=windows, GOARCH=amd64 und CGO_ENABLED=0. `go build '-ldflags=-s -w -H=windowsgui' -o $exe core.go workshop.go main_windows.go launcher_windows.go` mit Ziel build/NightCrow-Conan-Mod-Manager.exe in der Buildkopie. Zweimal erfolgreich, PE-Maschine 0x8664, Subsystem 2 (GUI). Beide Male SHA256 **E79065663B854DB53561A160029BE63611DA8B9E729B1E0F92C29EDDD5115FB8**. Gilt für denselben Pfad und Rechner. Keine Aussage über Bytegleichheit mit der historischen EXE.
- **Zusätzlich reproduziert** mit temporärer Diagnose in der Testkopie über `go test -v -run TestProbe core.go core_test.go probe_test.go`. Zu fixture(t) eine zweite Bibliothek mit 123456/First.pak und anderem Inhalt ergänzt. Bei drei Dateien zweimal nur zwei Treffer, erster Pfad wechselt mit Bibliotheksreihenfolge. loadStore akzeptierte null, {} und ein v1-Profil mit zweimal 123456/First.pak. applyList akzeptierte dieses Duplikat im synthetischen Spielordner. Die Diagnose protokollierte Ist-Verhalten und ist kein zusätzlicher bestandener Sicherheitstest.
- Keine GUI-Ausführung, kein Ingame-Test, kein Live-Abruf, kein echter USB- oder Zweitrechnertest. Keine Freigabe als Stable.

## Architekturentscheidung für die Projektleitung

| Option | Offline und USB | Profiltreue und Tests | UI und Wartung | Aufwand |
|---|---|---|---|---|
| Go/Win32 fortführen | Einzelne EXE, keine neue Runtime | Bestehende Logik und Tests direkt nutzbar | GDI, globale Zustände, DPI und Eingabe weiter von Hand | klein für Stabilisierung, hoch für umfangreiche UI |
| Go-Kern, moderne Oberfläche | Native Go-UI erproben, Runtime und Grafiktreiber offline prüfen | Identischer Kern, Adapter und UI-Zustände separat testbar | Skalierbare Ansichten möglich, Framework, Lizenz und Barrierefreiheit evaluieren | mittel |
| C#/.NET/WPF | Self-contained win-x64 möglich, Größe und [Single-File-Extraktion](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview) auf USB prüfen | Portierung braucht Vergleichstests für JSON, Pfade, Reihenfolge, Backup und Prozesslogik | XAML, MVVM und Datenbindung erleichtern flexible Layouts, zusätzliche SDK- und Wartungsbasis | hoch bei vollständiger Portierung |

**Empfehlung:** Für F01 Go/Win32 behalten. Die bestätigten Probleme liegen im Kern und sollten vor jedem UI-Wechsel durch Tests abgesichert werden. Für F02 nach Freigabe Profilmodell, Auflösung und Schreibvorgang von Dateisystem, Steam, Prozessprüfung und UI trennen. Danach moderne Go-Ansicht mit denselben synthetischen Profilen gegen Win32 bewerten. Bronze-Design beibehalten, PAK-Unterpfad neben dem Workshop-Titel sichtbar machen, Status je Artikel und Tastaturbedienung vorsehen. WPF erneut erwägen, falls die Go-Variante DPI, Bedienbarkeit oder Wartbarkeit verfehlt. Paketgröße, Offline-Kaltstart, Arbeitsspeicher, Scrollen und Laufwerkswechsel messen. Kein Framework ausgewählt.

## F01-Vorschlag und Abnahme

Voraussetzung ist die Freigabe der Projektleitung. Keine Umsetzung in F00.

1. **High – Datenintegrität.** Zuerst die drei Diagnosen als fehlschlagende Regressionen festhalten. Dazu Unicode, lokale Mods, mehrere PAKs je ID und geänderte Laufwerke. Abnahme verlangt identische v1-Reihenfolge und keine stillen Ersetzungen.
2. **High – Schreibschutz.** Auf 1 aufbauend Startziel, Prozess und Pfade vor Änderung absichern. Bei unbekanntem Status, Sperre, Backupfehler oder konkurrierender Änderung bleiben Originalbytes erhalten und Steam startet nicht. Vanilla und Wiederherstellung in Testkopie nachweisen.
3. **High – Workshop.** Unabhängig mit 51 IDs, Teilantworten, falscher App, ungültigem Cache, Redirects, Timeout und HTTP-Fehlern beginnen. Cache bleibt offline nutzbar. Separat genehmigter Live-Test mit öffentlichen IDs prüft echte Feldtypen, Titel und Bild.
4. **High – Abschluss.** Alle elf Bestandstests und neue Regressionen grün, Windows-Build mit Hash, isolierte GUI-Abnahme einschließlich Profilbildern, letztem Profil, Filter, Drag-and-drop, DPI und USB. Spielstart und Serverbeitritt bleiben gesondert freizugeben. Offene Punkte dokumentieren und der Projektleitung zur Entscheidung vorlegen.

Rückfall für F00 ist die unveränderte Übergabe. Für spätere praktische Versuche zuvor gesamten portablen Ordner separat sichern. Bei Bedarf abgenommene 1.0 aus dem Originalarchiv und passende Datensicherung verwenden. TXT-Import löst Pfade neu auf. Für bytegenaue Rückkehr auf demselben Rechner bei beendetem Spiel die passende Originalkopie verwenden. Keine produktive Wiederherstellung in F00.
