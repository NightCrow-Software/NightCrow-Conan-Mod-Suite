# Roadmap NC-CMS – Ziel 2.0

F00 abgenommen. F01 und F02 praktisch abgenommen (11/11). [F03](F03-BERICHT.md) praktisch bestanden, Windows-CI erfolgreich. [F04](F04-BERICHT.md) freigegeben und Windows-CI bestanden. [F05](F05-BERICHT.md) freigegeben und Windows-CI bestanden. [F06](F06-BERICHT.md) freigegeben und Windows-CI bestanden. [F07](F07-BERICHT.md) und RC1 praktisch abgenommen. [F08](F08-BERICHT.md) bis zum privaten Entwurf autorisiert. Keine Veröffentlichung. [Issues F01 bis F08](https://github.com/NightCrow-Software/NightCrow-Conan-Mod-Suite/issues). Versionsnamen sind Arbeitsziele, keine bereits veröffentlichten Releases.

| ID | Ziel | Priorität | Abhängigkeit | Akzeptanzkriterien |
|---|---|---|---|---|
| F00 | Bestandsaufnahme | High | — | Codeinventar, Baseline-Build/Tests, Risikoanalyse, Datenschutz, Architekturmatrix, Bericht; keine Produktionsänderung |
| F01 | 1.2 stabilisieren | High | F00 | Workshop-Titel/Preview live geprüft; Fehler-/Offline-Status; alle bisherigen Regressionen; Windows-Abnahme; kein Datenverlust |
| F02 | Architektur/Tests | High | F01 + Architekturfreigabe | Trennung UI/Kern/Adapter, reproduzierbarer Build, Windows-CI, kompatibles Profilformat, sichere Dateiersetzung |
| F03 | Launcher UI | High | F02 | [Zwei WPF-Prüfpunkte und Workshop-QS](ZWISCHENABNAHME.md) einschließlich automatischer Hintergrundaktualisierung, Offline-Cache und manuellem Abruf. Neues NightCrow-Branding, Schwarz, Silber, Eisblau und Glutrot, Raben-Branding und Icon mit geklärten Rechten, Dashboard, Bibliothek Liste/Kacheln, Profilbilder, skalierbares Layout, Tastatur, Drag-and-drop |
| F04 | Profilwerkzeuge | High | F02 | Profilvergleich: hinzugefügt/entfernt/verschoben/fehlend; Export/Import; Sammlungsvorschau; keine stillen Änderungen |
| F05 | Workshop/Server | Medium | F04 | Optionaler automatischer Metadatenrefresh mit Cache; Kollektionen prüfen/importieren, keine Auto-Abos; Serverprofile per bestätigter Liste/Datei; keine erdachte öffentliche Server-API |
| F06 | Diagnose und Hinweise | Medium | F04 | Read-only Logs mit Datenschutz; Update-Indizien und lokale Versionsprüfung nur bei belastbaren Daten; regelbasierte Abhängigkeiten/Konflikte mit Quelle, Unsicherheit und manueller Bestätigung |
| F07 | Release Candidate 2.0 | High | F03–F06 | Alle Muss-Kriterien, Windows-Tests auf zwei Rechnern, Regressionen, Rollback, private CI-Artefakte, Entwurfsrelease |
| F08 | Stable 2.0 | High | F07 | Vollständige praktische Abnahme und ausdrückliche Freigabe der Projektleitung |

Optionale spätere Funktionen: eigene Farbschemata, Release-Updatehinweise über GitHub (kein unbeaufsichtigtes Selbstupdate), weitere Karten/Serverprofile. Keine neuen Abos oder Dienste. Umfang nach Nutzen und Aufwand reduzieren, statt ungeprüfte Versprechen zu machen.
