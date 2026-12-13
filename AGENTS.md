# AGENTS.md – NightCrow Conan Mod Suite

## Auftrag und Zuständigkeit
- Projektsprache: Deutsch (UI, Anwenderdokumentation, Berichte). Code und technische Bezeichner konsistent zum Bestand.
- Die Projektleitung entscheidet über Architektur, Budget, praktische Abnahme und Freigabe. Codex entwickelt und testet; ChatGPT unterstützt Planung und Qualitätssicherung.
- Arbeite autonom innerhalb des freigegebenen Arbeitspakets, niemals über die Phasengrenze hinweg. Keine unnötigen Nachfragen; Annahmen und Blocker transparent dokumentieren.
- Originalstand 1.2 in Source/; keine komplette Neuentwicklung ohne Architekturentscheidung. Ziel 2.0 ist ein Vorschlag, nicht freigegeben.

## Unverhandelbare Anforderungen
- Windows 11 x64, Steam, Conan Exiles Enhanced. Portable Nutzung auf verschiedenen Rechnern und Laufwerken, auch vom USB-Stick in beschreibbarem Ordner. Keine festen Benutzer-/Spielpfade, kein Admin-Zwang, kein Cloud-Zwang oder zusätzliche kostenpflichtige Dienste.
- Bestehendes Profilformat v1 (Profiles.json, workshop_id/pak/local) verlustfrei lesen. Reihenfolge und Identität jeder PAK bleiben erhalten, auch wenn eine Workshop-ID mehrere PAKs hat. Schemawechsel nur mit Migration, Backup, Tests und Rollback.
- Modliste nur nach ausdrücklichem Anwenden ändern, nie während Conan läuft. Startprüfung vor Schreiben, bei unklarem Prozessstatus abbrechen. Fehlende, mehrdeutige, leere oder ungültige Dateien blockieren. Backup der vorherigen Liste bytegenau; bei Backupfehler kein Schreiben. Keine automatische Anwendung beim Start der App.
- Keine Spielstände, Serverdateien, Steam-Abos, EXEs, Anti-Cheat-Einstellungen oder Steam-Manifeste verändern. Vanilla erfordert Warnung. Keine Downloads oder Abos ohne Zustimmung. Keine Garantie für Neustartfreiheit bei unterschiedlichen Server-/Client-Versionen.
- Kein Geheimnis, echter Nutzername, privater Profilname, Pfad, Token, Screenshot oder echte Logdatei in Git. Synthetische Fixtures. Netzwerk nur für ausdrücklich vorgesehene öffentliche Steam-Informationen; Offline-Fallback, keine Telemetrie. Downloads untrusted, Host-/HTTPS-/Größenprüfung, Redirects begrenzen. Nicht blind Metadaten als Befehle/Dateipfade übernehmen.

## Entwicklung und Qualität
- Kleine, nachvollziehbare Änderungen. Tests zuerst bei Bugs, Kernlogik von UI/Netzwerk trennen. Keine Löschung produktiver Daten oder destruktiven Git-Befehle.
- Jede Aufgabe: Ziel, Akzeptanzkriterien, Abhängigkeiten, Priorität, Test/Abnahme, dokumentierte Ergebnisse. Prioritäten: Urgent akut kritisch; High P1/release-blockierend; Medium P2; Low P3/P4.
- Feature-/Fix-Branch, Pull Request und erfolgreiche CI vor Merge; main nicht direkt ändern. GitHub-Organisation NightCrow-Software, private Sichtbarkeit als Ziel. Repo-Erstellung, Push, PR/Merge und Veröffentlichungen nur nach expliziter Freigabe. Aktuelle zentrale Standards lesend prüfen, falls zugänglich; dieses Paket ersetzt sie nicht.
- Release-Artefakte ausschließlich aus erfolgreicher main-CI; Entwurf statt automatischer Veröffentlichung. Stable nur nach praktischer Abnahme und ausdrücklicher Freigabe. Kein signiertes Artefakt behaupten, wenn es unsigniert ist. Kein Schlüssel im Repository.
- Testdaten isolieren. Keine Anwendung auf reale Conan-Installationen in CI. Tests, Build, Windows-GUI und Ingame-Test getrennt berichten. Fehlende Tests als offen markieren.
- Vor neuen Abhängigkeiten Lizenz, Herkunft, Sicherheit, Portabilität und Wartbarkeit prüfen. Keine proprietären Banner/Workshopbilder ins Repository ohne Rechte. Keine automatische Installation, Veröffentlichung oder kostenpflichtige Nutzung ohne Freigabe.
- Dokumentiere bei jedem Paket: geänderte Dateien, Befehle, Testresultate, Risiken, Rückfallweg und nächste Abnahme. Bestehende Versionen und Benutzerdateien unverändert sichern.
