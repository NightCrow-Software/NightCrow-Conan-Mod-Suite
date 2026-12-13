# NC-CMS F01 · Stabilisierung der 1.2-Referenz

> [Korrigierte Zwischenabnahme](ZWISCHENABNAHME.md) · 11/11 bestanden. F01 praktisch abgenommen. WPF lädt das bestehende Profil mit 67 Einträgen. Die Projektleitung bestätigt die Übereinstimmung aller 67 Positionen mit Go. Frühere Statusangaben unten sind historisch.

Stand 13.12.2026 · [Issue #1](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/issues/1) · praktische Abnahme offen

Die 20 Dateien des initialen Imports wurden gegen das lokale SHA256-Verzeichnis geprüft. Die 19 ursprünglichen Übergabedateien, das F00-Protokoll und die vier dokumentierten Anpassungen bilden die Basis fc1e163. Der initiale Diff-Check meldete drei CRLF-Zeilen in zwei Textdateien. In diesem Zweig sind sie auf LF normalisiert. Das bisherige Verzeichnis und seine Codex-Referenzen bleiben separat.

## Tests

Windows 11 x64, Go 1.27.4 über WinGet GoLang.Go, MSI von go.dev mit erfolgreicher Hashprüfung. Keine Go-Fremdmodule. Die ursprünglichen elf Tests bestanden. Vor der Korrektur scheiterten TestLibraries, TestInvalidStore, TestRoundtripRestore und TestWorkshopContract an Mehrdeutigkeit, unerlaubten Ersatzpfaden, acht JSON-Fällen, doppelter Anwendung sowie ID- und App-Prüfung.

- scripts/Test.ps1 führt 18 Offline-Tests aus. Der 19. Test wird nur mit NC_PUBLIC_WORKSHOP_TEST=1 ausgeführt. Beide Varianten lokal erfolgreich. Für den Live-Test wurde nur die öffentliche ID 880454836 übertragen. Titel, 440900, HTTPS-Host und decodierbares Bild wurden bestätigt. Keine Inhalte in Git übernommen.
- scripts/Build.ps1 erzeugt die Win32-GUI mit trimpath und ohne VCS-Pfad. Lokal gesicherte unsignierte Referenz mit SHA256 A1CAA8B150F3A2D305C89930FBC6DD4E22D59DFE77B7DDD9C4D4723D7EFC1D00. Kein Release. Die CI prüft Pull Requests unter Windows und archiviert nur main-Push-Artefakte für drei Tage. Budgetgrenze für zusätzliche Actions-Kosten bei der Aufnahme auf null geprüft.
- Geprüft wurden synthetische Bibliotheken und PAKs, Unicode, mehrere PAKs je ID, Reihenfolge, Migration zwischen Wurzeln, Sperrdatei, Backupfehler, leere Datei, Prozessabbruch vor und unmittelbar beim Schreiben, Vanilla und Wiederimport, HTTP 403/429/503 im zweiten Batch und unvollständige Antworten.

## Schutz und Restgrenzen

Identische IDs mit abweichenden physischen Pfaden bleiben sichtbar. Kein automatischer Dateinamensersatz. Ungültige, doppelte oder unbekannte JSON-Daten blockieren das Speichern. Lokale Daten mit unbekannten Erweiterungen separat sichern und untersuchen. Workshop-Zähler unterscheiden neue, zwischengespeicherte und offene Einträge. Keine API-Weiterleitung und keine nicht bestätigte App-Zuordnung. Bei geändertem Bildschlüssel bleibt das bisherige Bild auf dem Datenträger.

Exklusive Schreibsperre, erneute Prüfung von Liste, PAKs, Spielstatus und Startziel unmittelbar vor dem Ersetzen. Ein externer Prozess kann danach weiterhin starten. Nach Absturz kann die Sperre verbleiben. Vor manueller Bereinigung alle Instanzen schließen und Zustand prüfen. Keine Garantie gegen beliebige Windows-Reparse-Points oder Stromausfall. GUI, echte Prozessnamensvarianten, USB-Zweitrechner, Spiel und Serverbeitritt bleiben separat abzunehmen. Rückfall über die unveränderte Übergabe bzw. abgenommene 1.0 mit passender Datensicherung. Keine produktiven Daten verändert.
