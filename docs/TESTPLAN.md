# Testplan und Freigabegates

Alle Dateisystemtests mit temporären, synthetischen Spiel-/Steam-Verzeichnissen; Netzwerk-Mocks standardmäßig. Kein echter Spielstart in CI.

| Test | Erwartung |
|---|---|
| Bestehende 11 Tests | Unverändert bestanden; Erweiterungen zusätzlich |
| Profil v1 / Roundtrip | Identitäten und Reihenfolge identisch; UTF-8/Unicode; keine absoluten Pfade in exportierten Modidentitäten |
| Unterschiedliche Laufwerke/Bibliotheken | Zielpfade neu aufgelöst; Mehrdeutigkeit sichtbar, keine stille Wahl |
| Ungültige/doppelte/fehlende/leere PAK | Kein Schreiben/Start; klare Meldung |
| Mehrere PAKs je Workshop-ID | Alle einzeln erhalten und sortierbar |
| Defektes Profil/Cache, read-only, Backupfehler | Keine destruktive Überschreibung; Fehler erklärt |
| Backup/Restore/Vanilla | Originalbytes erhalten; erfolgreiche Rückkehr; Vanilla-Warnung |
| Laufender/unklarer Spielprozess | Schreibvorgang blockiert; Prozessprüfung kurz vor Änderung |
| Workshop-Teilantwort/Timeout/403/429/503 | UI responsiv; Cache/Fallback, hilfreicher Status; keine unbegrenzten Retries |
| Unsichere URLs/Bilder | Blockiert; keine Ausführung, begrenzte Größe/Redirects |
| Profilvergleich/Import | Änderungen erklärt, Vorschau, Bestätigung, keine automatischen Abos |
| UI | 100/125/150/200 % DPI, Größenänderung, Tastatur, Drag-and-drop, lange Modnamen, 67+ Einträge |
| Portabilität | Windows x64, zwei echte Rechner mit unterschiedlichen Steam-Pfaden, USB-Ordner, offline, keine Adminrechte soweit beschreibbar |
| Live-Spielstart | Testkopie, tatsächliche Liste prüfen, Steam-Start, Serverbeitritt bei gleichen Mods; keine Garantie bei Updates |

Freigabeprotokoll je Phase: Version/Commit, Datum, Umgebung, Befehl, Ergebnis, Artefakt-SHA256, offene Risiken, Tester/Freigabe. Windows-CI und Kompilierung ersetzen keine praktische Abnahme. Bei Fehler: keine Stable-Freigabe, Rückfall auf vorherige EXE aus Original-ZIP; portable Daten separat sichern/wiederherstellen. Keine modded Spielstände mit falscher Liste öffnen.

## F03 · Regression aus der Zwischenabnahme

[Prüfpunkte 10 und 11 sowie Workshop-Szenarien](ZWISCHENABNAHME.md) vor und nach dem UI-Wechsel prüfen. Automatisierte Testprofile und persönliche Bestätigung getrennt protokollieren.
