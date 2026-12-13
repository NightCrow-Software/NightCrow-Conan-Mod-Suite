# NC-CMS F02 · Architekturentscheidung zur Abnahme

> [Korrigierte Zwischenabnahme](ZWISCHENABNAHME.md) · 10/11 bestanden. F01 praktisch abgenommen. WPF lädt das bestehende Profil mit 67 Einträgen. Der vollständige praktische Vergleich der Reihenfolge mit Go steht noch aus. Frühere Statusangaben unten sind historisch.

Stand 13.12.2026 · [Issue #2](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/issues/2) · vor F03 anhalten

## Entscheidungsvorlage

Die F00-Empfehlung, die bestehende Anwendung als Referenz zu behalten, ist durch den Vergleich weiter begründet. Für die portable Bedienoberfläche ist WPF ein geeigneter Kandidat. Eine vollständige Umschaltung auf C# bleibt offen. Der Go-Zweig enthält weiterhin die spielbezogenen Funktionen. Beide Programme haben eigene Namen und getrennte Ausgabepfade.

| Kriterium | Go 1.27.4 / Win32 | C# / WPF |
|---|---|---|
| Paket lokal | 7,1 MiB, einzelne x64-EXE | rund 140 MiB, eigenständiger win-x64-Ordner einschließlich Laufzeit |
| Oberfläche | Bestehende Bedienung, eigene GDI-Zeichnung und Pixelpositionen | XAML, flexible Spalten, Datenbindung und systemeigene Steuerelemente in der Prüfansicht |
| Wartung | Go-Standardbibliothek, jedoch UI und Prozesszugriff gekoppelt | Getrennte Projekte, zusätzlicher SDK- und Runtime-Updateaufwand |
| Sicherheit | Prozess- und Zielprüfung vor Anwendung, praktische Freigabe offen | Keine Produktivschreibfunktion in der UI. Wechsel des Spielstatus per Testadapter geprüft |
| Kompatibilität | Etabliertes v1-Format | Gemeinsame Fixtures, kein Nachweis für jedes Altprofil oder Dateisystem |

Der Größenvergleich betrifft unterschiedliche Funktionsumfänge. Self-contained vermeidet eine vorausgesetzte Benutzerinstallation. Unter Windows muss der vollständige Ordner kopiert werden. USB-Startzeit, Bildschirmwechsel und mögliche Probleme mit Virenscannern sind praktisch zu messen. Eine gemeinsame Go-DLL für WPF würde Bindings, zwei Toolchains und Fehlergrenzen schaffen. Deshalb vorläufig separate Prozesse ohne IPC, gemeinsame Testdaten und keine zweite produktive Schreiblogik.

## Aufbau

- Migration/Domain enthält v1-Identität, Namens- und Pfadprüfung, Reihenfolge und Auflösungsplan. Kein Netzwerk- oder Dateizugriff. Das Verschieben arbeitet auf einer Kopie.
- Migration/Adapters enthält UTF-8-JSON, Dateiscan, Workshop-Antwortparser und einen nur im Test aufgerufenen Ersetzungsadapter mit exklusiver Sperre, Sicherung und Prozessabfrage. File.Replace darf bei ungeeigneten Dateisystemen fehlschlagen. Keine destruktive Ersatzstrategie.
- Migration/Desktop stellt eine manuelle Leseansicht für lokale Profilkopien bereit. Kein automatischer Scan, Login, Download, Spielstart oder Speichern. Originalbytes bleiben unverändert. Begrenzung auf 16 MiB. Bei unbekannten Feldern, fehlenden Strukturen oder Dubletten keine stillschweigende Migration.
- Migration/Tests und Source/parity_test.go verwenden dasselbe synthetische Korpus. Compare.ps1 prüft Annahme oder Ablehnung, Auflösung und exakte CRLF-Ausgabe nach Verschieben, mit normalisierter Testwurzel. Zusätzliche Tests prüfen C#-Roundtrip, Mehrdeutigkeit, Workshop-Filter, Prozesswechsel, Vanilla und bytegenauen Rückweg. Keine echten Benutzerdaten.

## Nachweis und Reproduktion

Go und [.NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) wurden mit WinGet aus den offiziellen Quellen installiert. SDK 10.0.405 für win-x64 von Microsoft, Hashprüfung erfolgreich. Kein zusätzliches kommerzielles Paket. Plattformkomponenten werden mit dotnet restore bezogen. Die GitHub-Workflows fixieren Action-Commits, beschränken Token auf contents:read und verwenden ein Zeitlimit.

In PowerShell vom Projektstamm ausführen.

~~~powershell
./scripts/Test.ps1
./scripts/Build.ps1
./scripts/Compare.ps1
./scripts/Publish-Check.ps1
& ./build/ProfileCheck/NightCrow.ProfileCheck.exe --self-test | Out-Null
if ($LASTEXITCODE) { throw 'WPF-Selbsttest fehlgeschlagen' }
~~~

Lokaler Stand mit 15 bestandenen Go/.NET-Vergleichen und erfolgreichem WPF-Selbsttest. Der Selbsttest erzeugt ein Fensterobjekt und bindet ein synthetisches Profil. Sichtprüfung, Tastatur, Dateidialog, echte Datenträger und Ingame-Test offen. Kein Anspruch auf vollständige 1.2-Parität. Im Erstimport des Go-Tests fehlte workshop.go für moveMod, anschließend korrigiert.

## Offene Migration und Rückfall

Die produktive Steam-Erkennung, Prozessabfrage, Live-Netzwerk- und Bildcache-Funktionen, TXT-Import, Profileditor, Speichern und Starten bleiben im Go-Programm. Die C#-Implementierung übernimmt die Prüfstrecke. Vor einem Wechsel zusätzliche Grenzfälle für Unicode, alte Profilvarianten, Junctions, konkurrierende Anwendungen und exFAT/NTFS prüfen. Es gibt keine migrationsbedingten Benutzerdateien zurückzusetzen. Bei Problemen Prüfansicht schließen und freigegebene Bestandsversion mit separat gesicherten Daten weiterverwenden.

Vorschlag für F03 nach Entscheidung der Projektleitung: zuerst ein rein lesendes, skalierbares Dashboard mit Listen- und Kachelansicht auf synthetischen Testdaten. Messpunkte sind 100–200 % DPI, Tastatur, 67+ Einträge, 2 Geräte, Offline-USB und akzeptable Startzeit. Schreib- und Startzugriff erst nach gesondertem Gleichwertigkeitsnachweis. Alternativ Go/Win32 weiterführen, wenn Paketumfang oder Portabilität nicht akzeptiert werden.
