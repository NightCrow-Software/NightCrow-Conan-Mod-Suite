# WPF-Probe mit synthetischen Profilen

Im entpackten Testordner NightCrow.ProfileCheck.exe öffnen. Über „Profildatei öffnen“ die Datei go-v1.json wählen. Im Repository ist acceptance.json die gleichwertige Eingabe. Beide enthalten ausschließlich erfundene Daten. Keine Datei neben die produktive Go-EXE kopieren und keine Modliste anwenden.

## Profil 01 · Reihenfolge

| Position | PAK | Herkunft |
|---|---|---|
| 1 | Ziel/Zitadelle.pak | 900002 |
| 2 | Lokal/Ödland.pak | Lokal |
| 3 | Basis/Kern.pak | 900001 |
| 4 | Ergänzung/Zitadelle.pak | 900002 |
| 5 | A_Patch.pak | 900003 |

Die beiden Zitadelle-Dateien teilen eine ID und unterscheiden sich im Unterordner. Der alphabetisch erste Eintrag steht bewusst am Ende.

## Weitere Profile

- **02 · Umgekehrt** zeigt genau dieselben fünf Zeilen in umgekehrter Reihenfolge. A_Patch.pak steht an erster Stelle.
- **03 · Vanilla** zeigt 0 Einträge. Zeilen des vorherigen Profils dürfen nicht stehen bleiben.
- **04 · Langliste** zeigt 74 Einträge von Test/Teil_74.pak bis Test/Teil_01.pak absteigend. Zwei aufeinanderfolgende Zeilen teilen eine ID. Position 1 und 2 haben 910000, Position 73 und 74 haben 910036. Alle Sollwerte stehen in Sollreihenfolge.csv im Testpaket.
- Anschließend wieder 01 wählen und die fünf Ausgangszeilen prüfen.

Die synthetische Probe ist eine Vorprüfung. Die zwei offenen praktischen Punkte betreffen zusätzlich die Kopie eines vorhandenen Profils und den direkten Vergleich mit Go. Nur die Kopie öffnen, keine persönlichen Daten teilen.
