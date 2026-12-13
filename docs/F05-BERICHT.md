# NightCrow Conan Mod Suite · F05 · Workshop und Server

13.12.2026 · Issue #5 · Medium · Windows 11 x64 · interner unsignierter Prüfbuild

Den gesamten Ordner separat entpacken. NightCrow.ConanModSuite.exe startet regulär mit automatischer Workshop-Aktualisierung. Für den vollständig lokalen Einstieg im entpackten Ordner in PowerShell starten

    .\NightCrow.ConanModSuite.exe --offline

## Praktische Abnahme offen

1. Testprofile laden → Profilwerkzeuge → Workshop / Server. Simulierter Bestand aus Testprofil 01. Erwartet werden fünf eindeutige PAKs und null offene Einträge. Keine Netzwerkabfrage in der Testansicht.
2. Die zweite Zeile durch 900002 ersetzen und Liste prüfen. Zwei PAKs gehören zu dieser ID. Mehrdeutig muss die Übernahme blockieren. Ebenso einen doppelten Eintrag und eine unbekannte ID testen. Die erneute Eingabe hebt das vorherige Prüfergebnis auf.
3. Dialog schließen und erneut öffnen. Die vorgegebene Reihenfolge prüfen und als B bestätigen. Im Vergleich mit Profil 01 müssen alle fünf Positionen identisch sein. B nur unter neuem Dateinamen exportieren und offline mit Strg+O zurücklesen. Für die Simulation die Testdaten nicht als echtes Serverprofil verwenden.
4. Zum Live-Test Launcher außerhalb der Testprofile online starten und Bibliotheksscan abwarten. Unter Profilwerkzeuge → Workshop / Server eine öffentliche Steam-Workshop-Kollektions-ID oder den HTTPS-Link eingeben. Kollektion laden. Reihenfolge mit Steam und anschließend mit der bestätigten Serverliste vergleichen. Eine Sammlung ist kein Nachweis der tatsächlichen Serverreihenfolge.
5. Alternativ eine bestätigte UTF-8-Liste über TXT öffnen oder als Text eingeben. Pro Zeile eine ID. Bei mehreren PAKs je ID die relativen Pfade in der gewünschten Reihenfolge explizit angeben. Beispiel aus der Simulation

       900001
       900002|Ziel/Zitadelle.pak
       lokal|Lokal/Ödland.pak
       900002|Ergänzung/Zitadelle.pak
       900003

6. Auto anklicken, bis Manuell erscheint. Nach Neustart Cache und F5 prüfen. Manuell unterbindet automatische Metadaten- und Bildabrufe. Explizite Abrufe bleiben erlaubt. Offline sperrt auch den Kollektionsabruf. Bei Rückkehr zu Auto wird neu geladen. Einstellung in NightCrowData/manual.flag.

## Grenzen und Rückfall

Die TXT-Eingabe erwartet eine ID-Liste oder die Zuordnungen oben, keine absoluten Pfade und keine rohe modlist.txt. Bis 256 KiB pro Datei, 2000 Einträge. Abgleich gegen den letzten Scan des ausgewählten Bereichs. Bei Änderungen neu scannen. Kein Auslesen eines Servers, keine Abos, keine Mod-Downloads, kein Spielstart. Die Zuordnung prüft den lokalen Bestand, keine Versionsgleichheit mit einem Server. Ohne eindeutige Zuordnung bleibt nur die Vorschau. Die Bestätigung ersetzt die Auswahl B in den Profilwerkzeugen. Erst ein gesonderter Export erstellt eine neue Datei.

Online geht nur die extrahierte Kollektions-ID an die feste [Steam-Schnittstelle](https://partner.steamgames.com/doc/webapi/ISteamRemoteStorage#GetCollectionDetails). Der eingegebene Link wird nicht direkt geöffnet. Verschachtelte, doppelte und unklare Sammlungen werden abgelehnt. Kein Offline-Archiv für Kollektionen. Der bestehende Cache gilt für Titel und Bilder. Für den Rückfall den Launcher schließen und den getrennten F04-Ordner verwenden.

## Technische Prüfung

Branch codex/f05-workshop auf F04. Migration/Domain/ServerList, Adapters/SteamCollection und Feed, Launcher/ServerWindow, ToolsWindow, Shell, App sowie Tests/FeedTests ergänzt. Build, Windows-Workflow und Dokumentation fortgeschrieben. Keine neue Abhängigkeit.

    ./scripts/Compare.ps1
    ./scripts/Publish-Launcher.ps1
    & ./build/Launcher-F05/NightCrow.ConanModSuite.exe --self-test | Out-Null
    $LASTEXITCODE

Lokale Tests bestanden für sortierte und ungültige Steam-Antworten, Fremdlinks, mehrdeutige, doppelte und fehlende PAKs, relative Pfade, simulierte Übernahmebereitschaft und erneute Sperre nach Änderung. Go-Rücklesen, 15 Paritätsfälle, F03/F04-Regressionen und WPF-Selbsttest bestanden. Separater Live-Test über NC_COLLECTION_TEST_ID mit öffentlicher Testkollektion ergab 15 Einträge. Keine private Profil- oder Serverdatei verwendet. Windows-CI für F04 erfolgreich, für F05 separat offen. Kein Merge oder Release. Vor F06 anhalten.
