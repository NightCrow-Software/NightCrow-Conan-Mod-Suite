# NightCrow Conan Mod Suite 2.0.0

Portable Windows-Anwendung für Conan Exiles · Windows 11 x64 · Steam

## Erster Start

1. Das komplette ZIP in einen eigenen beschreibbaren Ordner entpacken. Auch auf einem USB-Laufwerk alle Unterordner mitnehmen. Die .NET-Laufzeit ist enthalten. Die Anwendung ist unsigniert.
2. Bestehende Profile und die aktuelle modlist.txt vor dem ersten Schreibzugriff separat sichern. Die bisherige Anwendung für einen Rückfall behalten.
3. NightCrow.ConanModSuite.exe starten. Für den Einstieg ohne Workshop-Abrufe aus PowerShell im entpackten Ordner ausführen

       .\NightCrow.ConanModSuite.exe --offline

4. Zum Kennenlernen Testprofile laden. In dieser Ansicht sind Anwendung auf das Spiel und Steam-Start gesperrt. Zum Verlassen mit Strg+O eine eigene Profilkopie öffnen oder neu starten.

## Profile und Ladereihenfolge

Eine Kopie der vollständigen Profiles.json aus dem Go-Manager neben der EXE wird beim Start geladen. Die Anwendung merkt sich die letzte Auswahl, ohne die Liste automatisch anzuwenden. Bei einem Rechnerwechsel müssen die Mods auf dem Zielrechner vorhanden sein.

Mit Strg+O eine Profilablage öffnen. Einzelprofile lassen sich unter Profilwerkzeuge über JSON importieren prüfen. A bezeichnet das Ausgangsprofil und B das Ziel. Profil B einzeln exportieren oder unter neuem Namen einer Kopie der ursprünglichen Ablage hinzufügen. Immer einen freien Dateinamen wählen.

Die Modbibliothek lässt sich mit Strg+F durchsuchen. Alt+3 zeigt die Ladereihenfolge. Einträge ziehen oder mit Alt+Pfeil hoch bzw. runter verschieben. Änderungen bleiben im Entwurf, bis sie in eine neue Datei exportiert werden. Das Anwenden auf das Spiel speichert keine Profildatei.

## Spiel und Modliste

Conan beenden. Spiel & Modliste öffnen, den Ordner mit ConanSandbox und die Workshop-Verzeichnisse prüfen. Aktuelle Liste liest modlist.txt. TXT importieren akzeptiert PAK-Pfade, ID/PAK oder eindeutige PAK-Dateinamen. Profil prüfen zeigt den aktuellen Entwurf.

Vor der Bestätigung Zielordner und Reihenfolge mit der Servervorgabe vergleichen. Nur anwenden schreibt ConanSandbox/Mods/modlist.txt. Anwenden & Spielen fordert danach bei eindeutigem Ziel den Steam-Start an. Bei Startfehler kann die neue Liste bereits aktiv sein. Während des Vorgangs keine weitere Anwendung parallel starten, die auf die Liste zugreift.

Vor dem Ersetzen wird eine vorhandene Liste unter Backups neben der EXE gesichert. Eine bisher fehlende Datei hat keine Vorgängersicherung. Über Sicherung eine passende Liste auswählen, prüfen und erneut anwenden. Bei abweichenden Pfaden TXT importieren und die neue Zuordnung kontrollieren. Für eine exakte Rückkehr bei inkompatiblen Sicherungen die unabhängige Originalkopie verwenden.

Vanilla leert die aktive Modliste nach Bestätigung. Keine modifizierten Spielstände ohne ihre benötigten Mods laden. Bei fehlenden, leeren oder mehrdeutigen PAKs zuerst die Installation und die Bibliotheksauswahl prüfen.

## Workshop, Server und Diagnose

Online fragt die App öffentliche Moddaten anhand der Workshop-IDs ab. Auto und Manuell schalten die Hintergrundaktualisierung um. F5 aktualisiert manuell. Offline sperrt den Abruf. Titel und Bilder können aus dem Cache stammen.

Unter Profilwerkzeuge → Workshop / Server eine öffentliche Steam-Kollektion oder bestätigte UTF-8-Liste prüfen. Je Zeile eine ID, bei mehreren Dateien je ID den relativen Pfad ergänzen, etwa 900002|Set/Kern.pak. Erst nach Bestätigung als B übernehmen und exportieren. Keine automatischen Abos. Eine Kollektion garantiert keine passende Serverreihenfolge.

Diagnose wertet lokale Logmuster, selbst gepflegte Regeln und Prüfsummen aus. Die Beispieldateien sind synthetisch. Zeitstempel und Regeln liefern Hinweise, keine gesicherte Diagnose. Die Inhalte von Profilen, Backups und NightCrowData gehören nicht in öffentliche Fehlerberichte.

BUILD.txt enthält Quellstand und CI-Lauf. SHA256SUMS.txt enthält die Prüfsumme der EXE.
