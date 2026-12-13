# NightCrow Conan Mod Suite · F06 · Diagnose und Hinweise

13.12.2026 · Issue #6 · Medium · Windows 11 x64 · interner unsignierter Prüfbuild

Den gesamten Ordner separat entpacken. Für den vollständig lokalen Test im entpackten Ordner in PowerShell starten

    .\NightCrow.ConanModSuite.exe --offline

Unten rechts Diagnose wählen. Der Dialog selbst verwendet kein Netzwerk. Beim regulären Online-Start kann der Launcher weiterhin Steam-Metadaten aktualisieren. Die Diagnose öffnet Dateien nur zum Lesen und erstellt weder Berichte noch Kopien. Die Anzeige gilt jeweils für die letzte Prüfung.

## Praktische Abnahme offen

1. Testprofile laden, Profil 01 wählen und Diagnose öffnen. Beispiel anzeigen erzeugt vier synthetische Hinweise. Das Beispiel trifft keine Aussage über echte Mods.
2. Log prüfen und Beispiele/Log-Beispiel.txt öffnen. Erwartet werden zwei Ladeprobleme als eine Gruppe und ein Versionshinweis. Nur Kategorien, Trefferzahl und erste/letzte Zeile erscheinen. Der Marker aus der Datei darf nicht in der Anzeige stehen.
3. Regeln laden und Beispiele/Regeln-Beispiel.txt öffnen. Für Profil 01 erscheinen eine fehlende Abhängigkeit und ein möglicher Konflikt. Die dritte Regel ist erfüllt. Die Beispiele sind frei erfunden. Einen Hinweis wählen, Als geprüft markieren zuerst abbrechen und dann bestätigen. Der Haken dokumentiert nur die Durchsicht in dieser Ansicht. Bei einer neuen Prüfung verschwindet er.
4. Eine separate PAK-Kopie mit einer bekannten SHA-256-Referenz vergleichen. Für einen reinen Funktionstest den Wert mit Get-FileHash ermitteln. Bei gleichem Wert ist Übereinstimmung zu erwarten. Eine Ziffer ändern, erneut vergleichen und auf Abweichung prüfen. Der Test mit selbst ermitteltem Hash bestätigt keine veröffentlichte Version. Die Datei bleibt unverändert.
5. Mit einer Profilkopie außerhalb der Testprofile und abgeschlossenem Scan Workshop-Zeiten prüfen. Ein jüngerer Zeitstempel im Cache ist nur ein Indiz. Ohne verlässliche Metadaten oder bei mehreren lokalen Treffern bleibt die PAK ungeprüft. Ein fehlender Hinweis belegt keine Aktualität. Es gibt keine automatische Änderung an Profil, Abos oder Ladereihenfolge.

## Daten und Grenzen

Nur lokale Dateien auf festen oder wechselbaren Laufwerken, keine Verknüpfungen. UTF-8-Log oder TXT bis 16 MiB. Englische Textmuster zu Abbruch, Speicher, Version, Ladefehler, Zeitüberschreitung und Fehlerzeilen sind heuristisch. Es gibt Fehlalarme und nicht erkannte Meldungen. Logtext, Pfad, IP und Benutzername werden nicht als Diagnoseergebnis ausgegeben.

Regeln sind UTF-8-TXT bis 64 KiB und 500 Regeln. Je Zeile gilt braucht|ID|ID|Quelle oder konflikt|ID|ID|Quelle. Kommentare beginnen mit #. Quelle ist eine selbst vergebene Kennung aus Buchstaben, Zahlen, Leerzeichen, Punkt, Bindestrich oder Unterstrich bis 64 Zeichen. Keine persönlichen Daten verwenden. Regeln betreffen nur Workshop-IDs im aktuellen Entwurf. Die Herkunft und Gültigkeit müssen manuell geprüft werden. Keine mitgelieferte Datenbank realer Konflikte.

Die Zeitprüfung nutzt den letzten Bibliotheksscan und den verfügbaren Workshop-Stand, der veraltet sein kann. Das Dateidatum kann sich beim Kopieren ändern. SHA-256 vergleicht den Inhalt mit der eingegebenen Referenz, ohne neuere oder ältere Versionsnummern abzuleiten. Zum Rückfall F06 schließen und den getrennten F05-Ordner verwenden.

## Technische Prüfung

Branch codex/f06-diagnose auf F05. Migration/Domain/Diagnostics, Adapters/Inspection, Launcher/Diagnosis, Shell, App, Projektdatei und Testbeispiele ergänzt. Migration/Tests/DiagnosisTests und Program prüfen Logschutz, Abbruch, Größenlimit, Kodierung, Regeln, Zeitvergleich, SHA-256 und unveränderte Testdateien. Workflow, Buildskript, Roadmap, README und AGENTS fortgeschrieben. Keine neue Abhängigkeit.

    ./scripts/Compare.ps1
    ./scripts/Publish-Launcher.ps1
    & ./build/Launcher-F06/NightCrow.ConanModSuite.exe --self-test | Out-Null
    $LASTEXITCODE

Lokale Regressionen, 15 Go/.NET-Vergleiche, fünf Go-Rücklesefälle, vier F04-Exportprofile sowie synthetische F06- und WPF-Tests bestanden. Keine echten Nutzerlogs oder Spieldateien für die Tests verwendet. F05-Windows-CI erfolgreich. F06-Push, Windows-CI und praktische Abnahme separat offen. Kein Merge oder Release. Vor F07 anhalten.
