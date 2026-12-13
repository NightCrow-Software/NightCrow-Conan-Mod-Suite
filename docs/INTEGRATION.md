# NC-CMS · Integration A bis D · 13.12.2026

> [Korrigierte Zwischenabnahme](ZWISCHENABNAHME.md) · 10/11 bestanden. F01 praktisch abgenommen. WPF lädt das bestehende Profil mit 67 Einträgen. Der vollständige praktische Vergleich der Reihenfolge mit Go steht noch aus. Frühere Statusangaben unten sind historisch.

**Entscheidungsstand:** F00 abgenommen, F01 und F02 zur Prüfung. Go bleibt die Referenz. Die C#-Migration umfasst einen überprüfbaren Teil der Anwendung. Keine Stable-Freigabe und kein Beginn von F03.

## A · Umgebung und sichere Synchronisierung

Windows 11 x64, PowerShell 7.6.9, Git 2.56.1, GitHub CLI 2.106.1. Benutzervorgabe main für neue Repositories. Git-Autor NightCrow mit kontoabhängiger Noreply-Adresse außerhalb des Arbeitsbaums. Der persönliche GitHub-Dialog wurde durch die Projektleitung bestätigt. Board-Zugriff über project ist wirksam. Keine Änderung der Organisationsrichtlinien. Go 1.27.4 und .NET SDK 10.0.405 über WinGet mit erfolgreicher Hashprüfung. Siehe [Go-Releases](https://go.dev/doc/devel/release) und [Microsoft-Lebenszyklus](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

Server Control Center von ebe534c6 auf b6329aae nach Prüfung der Quelle, sauberen Arbeitskopie, Zielpfade, Commit-Grenzen und Abstammung per Fast-forward synchronisiert. Sicherungszweig backup/pre-hub-ebe534c6. Keine abweichenden lokalen Commits, 13 neue Commits. Prüfung in separater lokaler Kopie mit go test -count=1 ./... in 112,484 s und go vet ./... erfolgreich. Ein zusätzlicher Prüflauf mit 50 s war zu kurz. [Hub-PR #14](https://github.com/NightCrow-Software/NightCrow-Server-Control-Center/pull/14) aus getrennter Kopie, [PR-CI](https://github.com/NightCrow-Software/NightCrow-Server-Control-Center/actions/runs/49100615090) erfolgreich.

## B · GitHub

Die [private Ausgangsbasis](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/commit/fc1e163e37ceacaa46504f0b28d6b3867967211b) bleibt auf main. AGENTS-Vorlage und CI sind Gegenstand der Entwürfe. Der [Developer Hub](https://github.com/orgs/NightCrow-Software/projects/1/views/1) enthält die acht [Phasen-Issues](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/issues) mit Priorität, Typ, Projekt und Zielversion. NC-CMS und NC-FES kamen zu den zehn bisherigen Projektoptionen hinzu. SCC #3 auf Bestanden und #5 auf Bereit gemäß dokumentierter Abnahme. Keine Terminannahmen. Die Roadmap steht in docs/ROADMAP.md.

## C · Referenz

[PR #9](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/pull/9) auf main, [Windows-Lauf](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/actions/runs/49100568659) erfolgreich. 18 automatisierte Offline-Tests sowie ein lokal ausdrücklich aktivierter Test mit öffentlichen Steam-Metadaten und Bild. Die Builds aus F01 und der F02-Kopie ergaben denselben Go-Hash. Details, Grenzen und Rückweg im [F01-Bericht](F01-BERICHT.md).

## D · Migration

[PR #10](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/pull/10) basiert auf #9. [Architektur und Abnahme](F02-ARCHITEKTUR.md). Die zweite Richtung des Tests fand ein zusätzliches serialisiertes Feld key. Es ist jetzt intern. Fünf gültige v1-Datensätze wurden nach C#-Serialisierung durch Go semantisch identisch zurückgelesen. Die übrigen zehn Fälle wurden abgewiesen. Die Originaldaten werden nicht überschrieben. Das eigenständige WPF-Paket bestand einen Selbsttest aus einem separaten Ordner mit anderem Arbeitsverzeichnis. Kein Nachweis für einen echten Zweitrechner. Der maßgebliche CI-Stand ist der letzte Lauf auf dem jeweiligen PR-Commit.

## Nächste Freigaben

1. PR #9 prüfen und praktisch abnehmen. Keine echten Spieldaten für die Prüfung verwenden. Freigabe und Merge getrennt dokumentieren.
2. #10 nach #9 auf main ausrichten und die CI auf dem endgültigen Stand nochmals prüfen. Den Hub-Entwurf separat beurteilen.
3. Vor F03 Kosten der größeren Distribution, weitere Parität und UI-Richtung abnehmen. Produktive Anwendung bleibt der Go-Version vorbehalten. Keine Übernahme von C#-Testadaptern ohne gesonderte Prüfung.
4. Erst aus erfolgreicher main-CI ein unverändertes Artefakt mit Hash, Commit und Run-ID zur Freigabe vorlegen. PR-Builds sind keine Releases. Ohne praktische Abnahme und Abschlussfreigabe keine Stable-Veröffentlichung.

Rückfall über den abgenommenen Vorgänger samt eigener Sicherung. Kein erzwungener Push und kein Zurücksetzen des Hauptzweigs. Die F02-Prüfansicht hinterlässt keine Änderungen an Profilen oder Spielinstallationen.
