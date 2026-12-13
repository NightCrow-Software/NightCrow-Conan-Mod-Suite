# F08 · Freigabeprotokoll für Version 2.0.0

13.12.2026 · Issue #8 · Priorität High · abhängig von F07

## Bestätigte Abnahme

Die Projektleitung hat die praktische F07-Prüfung auf zwei Rechnern einschließlich USB, Backup, Wiederherstellung, Spielstart und Serverbeitritt bestätigt. PRs #9 bis #15 wurden integriert. Für den anschließenden privaten RC1 aus main wurde die vollständige praktische Abnahme separat bestätigt.

| Nachweis | RC1 |
|---|---|
| Quellstand | 7293855bdbb2ce98c59ad4a9e1053ef6e76cf0f4 |
| Windows-CI | [49167644767](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/actions/runs/49167644767) |
| Privates Artefakt | 16698224730 |
| ZIP SHA-256 | 4B3030DCEEFA821B030A234F6F11C1775E5004CA0FE14989B422E23250E50BD6 |
| EXE SHA-256 | 74FEAF1BCE72EBBE659B3C7E9B3D746C0C8256535C932314F8F61CFB132D4852 |

## Umfang der Freigabe

F08 umfasst Push, Pull Request, Integration nach erfolgreicher Windows-CI und einen privaten Entwurf aus dem geprüften main-Artefakt. Keine Veröffentlichung. RC1 bleibt als privater Rückfallstand erhalten.

Das Launcher-Projekt, die sichtbare Version, der Dateiname synthetischer Vorschauen und die Paketdokumentation wechseln von der internen Phasenbezeichnung auf 2.0.0. Buildskript und Windows-Workflow verwenden ein separates Ausgabeverzeichnis. Die Funktionalität für Spiel, Profile, Workshop und Diagnose bleibt unverändert.

## Nachweise für den Entwurf

Lokale Prüfung mit ./scripts/Compare.ps1, ./scripts/Publish-Launcher.ps1 und NightCrow.ConanModSuite.exe --self-test im Ausgabeordner. Die Windows-CI prüft zusätzlich die Go-Referenz und WPF-Prüfansicht. Tests nur mit synthetischen Daten. Vor dem Entwurf die Versionsangaben, Quellstand, Run-ID, Prüfsummen und den Selbsttest der entpackten main-Dateien prüfen. Die konkreten Ergebnisse für den nach diesem Commit erzeugten Build stehen in [Issue #8](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/issues/8).

Der Versionswechsel erzeugt ein neues Paket. Die praktische Freigabe von RC1 wird nicht als Abnahme dieser neuen Binärdateien gezählt. Vor Veröffentlichung das identische Paket nach [Testplan](TESTPLAN.md) prüfen und eine ausdrückliche Veröffentlichungsfreigabe dokumentieren. Rückfall über die getrennt aufbewahrte Vorgängerversion und die unabhängigen Sicherungen gemäß [Startanleitung](START-2.0.md).
