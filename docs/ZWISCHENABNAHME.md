# Zwischenabnahme F01/F02 · 13.12.2026

**11 von 11 bestanden. Die praktische Zwischenabnahme F01/F02 ist abgeschlossen.** Die Projektleitung hat das Laden eines bestehenden Profils mit 67 Einträgen im WPF-Prüfbuild bestätigt. Die Projektleitung bestätigt die Übereinstimmung aller 67 Positionen mit Go. [Windows-CI des Prüfbuilds](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/actions/runs/49104433739) erfolgreich. Private Profildaten und Screenshots werden nicht übernommen.

Die früheren Stände 7/11, 9/11 und 10/11 sind überholt. Die beiden Workshop-Anzeigen waren zunächst ungeprüft, weil der manuelle Abruf übersehen wurde. Die Projektleitung hat F01 praktisch abgenommen. Eine Stable-Freigabe steht aus.

| Nr. | Praktischer Prüfpunkt | Ergebnis |
|---|---|---|
| 1 | Go-Referenz startet fehlerfrei | Bestanden |
| 2 | Bestehendes Serverprofil wird korrekt geladen | Bestanden |
| 3 | Modliste und Backup werden korrekt geschrieben | Bestanden |
| 4 | Conan startet mit dem ausgewählten Profil | Bestanden |
| 5 | Serverbeitritt ohne zusätzlichen Neustart | Bestanden |
| 6 | USB-Betrieb auf einem zweiten Rechner | Bestanden |
| 7 | WPF-Prüfbuild startet fehlerfrei | Bestanden |
| 8 | Workshop-Modnamen werden angezeigt | Bestanden |
| 9 | Workshop-Vorschaubilder werden angezeigt | Bestanden |
| 10 | WPF liest eine Kopie eines bestehenden Profils | Bestanden |
| 11 | Reihenfolge in Go und WPF stimmt für das bestehende Profil überein | Bestanden |

Nach „Workshop-Daten laden“ wurden 74 Workshop-Einträge erfolgreich geladen, 0 blieben offen. Dies belegt die Punkte 8 und 9 im berichteten Lauf. Die Anzahl ist kein zusätzlicher Prüfpunkt. Die Zuordnung zu den Builds erfolgt über die Bezeichnungen der Projektleitung. Ein Hashvergleich auf dem Zweitrechner wurde nicht gemeldet.

## Workshop und F03

Der manuelle Abruf sammelt eindeutige IDs aus Bibliothek und aktiver Liste. Der Hintergrundabruf arbeitet in Gruppen von bis zu 50 IDs. Die Anwendung prüft angeforderte ID, Ergebnis, App-ID 440900 und Titel. Die Ergebnisverarbeitung ergänzt den lokalen Cache, aktualisiert Listen und lädt bei Auswahl eine geprüfte Bilddatei oder Vorschau. Die Statuszeile trennt neu, Cache und offen. Im aktuellen Stand erscheint bei Bildfehlern ein allgemeiner Hinweis. Es gibt keinen bestätigten Workshop-Defekt und keine Änderung am abgenommenen Programm.

Für F03 vorgesehen, noch nicht implementiert:

- Beim Start Cache und PAK-Namen sofort anzeigen, nach dem ersten Scan automatisch im Hintergrund aktualisieren. UI bleibt auch bei Timeout bedienbar. Manuellen Abruf erhalten, parallele Doppelabrufe vermeiden. Offline-Einstellung und Datenschutz vor Netzwerkzugriff berücksichtigen.
- Offline, fehlende IDs, Teilantworten, HTTP 403/429/503, Timeout, beschädigter oder nicht speicherbarer Cache sowie blockierte, zu große oder ungültige Bilder unterscheidbar melden. Bei Ausfall letzten gültigen Stand behalten. Keine privaten Pfade, Profilnamen oder vollständigen URLs protokollieren.
- Mit verzögerten Antworten, fehlendem Netz, 51 und 74 IDs sowie manuellem Wiederholen testen. Titel oder Bilder dürfen Reihenfolge und Identität nie verändern. Das neue NightCrow-Branding und die Rechteprüfung bleiben Teil des F03-Auftrags.

## Prüfablauf und F03-Regression

1. **Bestehende Kopie.** Bei geschlossener Anwendung eine Kopie der bisherigen Profiles.json in einen getrennten privaten Ordner legen. Nur diese Kopie im WPF-Prüfbuild über „Profildatei öffnen“ wählen. Profilanzahl und Auswahl mit Go vergleichen. Die Kopie muss unverändert bleiben.
2. **Ladereihenfolge.** In beiden Ansichten dasselbe gespeicherte Profil ohne ungespeicherte Änderungen wählen. Anzahl und alle Positionen inklusive vollständigem relativem PAK-Pfad, Workshop-ID bzw. lokal vergleichen. In Go bei gleichen Titeln die Details nutzen. Keine Liste anwenden und kein Spiel starten. Für Abweichungen reichen anonymisierte Positionen und Beobachtungen.
3. Beide Punkte bei F03 nach jeder Änderung der Darstellung erneut prüfen. Keine echten Dateien an Issues anhängen.

## Automatisierte Ergänzung

Mit scripts/Compare.ps1 werden die bisherigen 15 Vergleiche und fünf Rückleseprüfungen ausgeführt. Zusätzlich erzeugt TestOrderFixture aus Migration/OrderTests/acceptance.json mit Go eine v1-Datei. Der STA-Test verwendet die XAML- und Ereignisdateien der Prüfansicht, öffnet die Datei über Portable.OpenAsync und prüft die WPF-Datenbindung positionsweise. Erwartet sind 5, 5, 0, 74 und nach Rückwahl 5 Einträge. Eingabebytes müssen unverändert bleiben. Lokal bestanden. Keine visuelle Abnahme, kein Dateidialogtest und kein Nachweis für jedes Altprofil. WPF akzeptiert hier UTF-8-v1-Daten bis 16 MiB. Bei unbekannten Feldern, ungültigen oder doppelten Einträgen ist eine separate Prüfung nötig.

Die synthetischen Daten und [Sollwerte](../Migration/OrderTests/ANLEITUNG.md) sind für die Probe vorgesehen. Keine Workshop-Abfrage mit den erfundenen Test-IDs. Produktionscode und bisherige Builds bleiben unverändert. Rückfall durch Schließen der Prüfansicht. Historische Protokolle beschreiben den damaligen Stand.

## Nachtrag zur Dateiauswahl (Issue #2)

Der frühere Dateidialog zeigte auch Programmkonfigurationen an. Die allgemeine Meldung ließ sich mit diesen Dateien erklären. Welche konkrete Exportdatei ausgewählt wurde, ist unbekannt. Die erneute Prüfung hat das Laden bestätigt. Damit ist der zuvor offene Punkt 10 bestanden.

Der neue Prüfbuild filtert zuerst auf Profiles*.json und go-v1.json. Umbenannte Kopien lassen sich unter „Alle JSON-Dateien“ wählen. „Testprofile laden“ nutzt ausschließlich mitgelieferte Beispiele. Testdaten sind in der Statuszeile gekennzeichnet. Die Go-Anwendung speichert beim Speichern von Profilen eine gemeinsame Profiles.json neben der Go-EXE. Die Dateien mit den Endungen .deps.json und .runtimeconfig.json gehören zur Anwendung.

Der ursprüngliche Diagnosetest scheiterte am Hinweis für Programmdateien. Jetzt werden diese, Einstellungen, Einzelprofile, fehlende Felder, falsche Version, ungültiges JSON und Dateizugriffsfehler unterschieden. UTF-8 mit BOM wird lesend toleriert. Der WPF-Selbsttest prüft beide Programmdateien und den Wechsel zu den synthetischen Testprofilen über denselben Ladepfad. Die Skripte Compare.ps1 und Publish-Check.ps1 sowie der Selbsttest mit --self-test bestanden lokal. Kein geänderter Spielzugriff, kein Schreiben von Benutzerprofilen. Rückfall durch Schließen und Weiterverwenden des bisherigen Prüfbuilds.
