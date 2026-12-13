# NightCrow Conan Mod Suite · F03-Prüfanleitung

Stand 13.12.2026 · Windows 11 x64 · interner, unsignierter Prüfbuild

Den gesamten Ordner in ein eigenes beschreibbares Verzeichnis entpacken. NightCrow.ConanModSuite.exe starten. Das .NET-Laufzeitsystem ist enthalten. Für einen ersten Start ohne Netzwerkanfragen in PowerShell im entpackten Ordner ausführen

    .\NightCrow.ConanModSuite.exe --offline

F01/F02 sind mit 11/11 praktisch abgenommen. Der Go-Abruf lieferte 74 Einträge bei 0 offenen IDs. Das war die Referenzprüfung. Die Projektleitung hat die praktische F03-Zwischenabnahme für den Prüfbuild `1f3d778` am 13.12.2026 als bestanden bestätigt. Die Bestätigung gilt für die Gesamtprüfung. Für einzelne Varianten wie USB und DPI-Stufen liegen keine separaten Ergebnisse vor. Push, Entwurfs-PR und Windows-CI stehen aus. Vor F04 anhalten.

## Prüfanleitung für Wiederholungen

Die Kästchen sind eine leere Vorlage für erneute Tests.

- [ ] Start, Rabenemblem, Wortmarke, Banner und Symbol prüfen. Bei 100, 125, 150 und 200 % Skalierung Fenster ändern, Tab-Navigation und Tastaturfokus testen. Die Detailspalte entfällt bei wenig Platz. F2 oder Doppelklick öffnet die Details.
- [ ] Testprofile laden. Erwartet werden 5, 5, 0 und 74 Einträge. Die ersten zwei Reihenfolgen sind gegenläufig. Testprofile nutzen keine Workshop-Aktualisierung. Liste und Kacheln wechseln, mit Strg+F nach Teil_74 suchen. Zum Verlassen eine Profilkopie öffnen oder neu starten.
- [ ] Strg+O öffnet eine Kopie der vollständigen Go-Profilablage Profiles.json. Alternativ eine Kopie vor dem Start neben die EXE legen. Mit Alt+3 alle PAK-Pfade, lokale Einträge und Workshop-IDs positionsgenau mit Go vergleichen. Die Bibliothek sortiert separat nach Titel. Alt+1 zeigt die Übersicht, Alt+2 die Bibliothek.
- [ ] In der Reihenfolge per Ziehen oder Alt+Pfeil hoch/runter verschieben. Eingabe entfernt oder ergänzt in der Bibliothek. Entwurf zurücksetzen, Verwerfen abbrechen und bestätigen. Nach Neustart muss die Originalreihenfolge erhalten sein. Die Quelldatei vor und nach dem Test per Get-FileHash vergleichen.
- [ ] PNG/JPEG als Profilbild zuordnen, nach Neustart kontrollieren und mit Umschalt+Klick auf Profilbild ändern zurücksetzen. Portablen Ordner auf zweitem Laufwerk prüfen.
- [ ] Online mit Profilkopie starten. Während des Ladens navigieren. Titel und Bilder sollen automatisch nach dem Scan erscheinen. F5 aktualisiert manuell. Über den Online-Schalter offline gehen, neu starten und Titel/Bilder aus dem Cache prüfen. Bei getrenntem Netz müssen PAK-Namen und Reihenfolge erhalten bleiben. Abweichungen nur mit anonymisierten Soll- und Istwerten melden.

## Daten und Grenzen

Die App sucht lesend Steam-Bibliotheken und lokale Mods. Über das Ordnersymbol in der Bibliothek lässt sich alternativ ein einzelner Ordner 440900 oder Mods untersuchen. Fehlmeldungen beziehen sich auf die gescannten Verzeichnisse. Eine unvollständige Suche beweist keine fehlende Installation.

Online werden die eindeutigen Workshop-IDs aus Scan und ausgewähltem Profil in Gruppen bis 50 an Steam gesendet. Bis zu vier Bildabrufe gleichzeitig, HTTPS mit Hostprüfung und maximal 12 MiB je Bild. Das Laden der Testprofile stoppt weitere Anfragen, der normale Start kann bereits vorher online sein. Für durchgehend netzfreien Betrieb --offline verwenden.

NightCrowData neben der EXE enthält den Modusschalter, Workshop-Metadaten, Bilder und namensbezogene Profilbilder. Gleichnamige Profile verschiedener Dateien teilen ein Bild. Dieser Ordner gehört weder in Git noch in weitergegebene Prüfpakete. Ohne Schreibzugriff können Einstellungen und Cache verloren gehen. Keine automatische Anwendung, kein Profilüberschreiben, kein Spielstart, keine Abos. Für den Rückfall den Launcher schließen und die bisherige Go-Version separat verwenden.

## Technische Qualitätssicherung · Issue #3 · High · abhängig von F02

Migration/Launcher enthält WPF, Suche und das freigegebene Branding. Migration/Adapters/Feed.cs trennt Steam und Cache von der UI. Migration/Tests ergänzt Fehlerfälle. Build und CI stehen in scripts/Publish-Launcher.ps1 und .github/workflows/windows.yml. Roadmap, README, AGENTS und Git-Ausschlüsse sind angepasst. Keine zusätzlichen Pakete.

Lokale Prüfungen im Projektstamm

    ./scripts/Compare.ps1
    ./scripts/Publish-Launcher.ps1
    & ./build/Launcher/NightCrow.ConanModSuite.exe --self-test | Out-Null
    $LASTEXITCODE

15 Go/.NET-Vergleiche, fünf Go-Rücklesefälle und die Reihenfolgetests bestanden. Simulierte HTTP-Tests bestanden für 51/74 IDs, verzögerte und unvollständige Antworten, parallelen Aufruf, Fremd-App, 403/429/503, Timeout, beschädigten Cache, Offline-Bild, blockierte Umleitung, Übergröße und ungültige Bilddaten. Ein alter Bildstand bleibt bei Abruffehlern verfügbar.

Der WPF-Test prüft die vier Beispiele, Rückverschieben, Suche und Netzwerksperre der Beispiele. Erwarteter Exitcode 0. Die Option --preview erzeugt zusätzlich vier synthetische Ansichten neben der EXE. Layout in 760 × 525 und 1280 × 790 gerendert. Das deckt keine echte Monitorumschaltung ab. CI separat im Pull Request prüfen. Keine F03-Live-, USB- oder Ingame-Abnahme durch die Automatisierung. Kein Merge oder Release.
