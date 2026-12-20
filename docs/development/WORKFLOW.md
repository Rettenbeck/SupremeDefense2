# Iterative Entwicklung und Releases

REQ-PROJ-002, REQ-TEST-001. Nutzer entscheidet Vision/Gameplay und testet Windows praktisch; KI konzipiert, implementiert, testet, dokumentiert, paketiert. Chat als Diskussionsmedium, Repository als Single Source of Truth. Nach jeder Phase vollständiger lauffähiger Stand entsprechend Implementierungsumfang; v0.0.0 ist vereinbarte Ausnahme (Dokumentationsbasis). Später idealerweise zusätzlich startbares Windows-Binary.

## Jede Iteration

1. Genaues Repo/Version einlesen, offene Fragen und letzten Teststand prüfen; Feedback reproduzieren.
2. Scope und Akzeptanzkriterien festhalten, Nichtziele und wichtige neue Entscheidungen mit Nutzer klären.
3. Implementieren (oder dokumentieren/evaluieren), Tests nah an Requirements, Regressionen.
4. Überprüfen: Build, Test, Setup, Benchmark je Scope, Einschränkungen/Umgebung notieren. Keine ungeprüfte Funktion behaupten.
5. Requirements/Implementierungsstatus, Decision Log, ggf. ADRs, Context, Roadmap, Known Issues, Changelog und Version konsistent aktualisieren.
6. Git-Commit/Tag und vollständiges verifiziertes ZIP; keine Secrets, unnötigen Caches, ungeklärte Assets. Nutzer kann in VS Code entpacken/öffnen.
7. Nutzer-Praxistest und Feedback; neue Runde.

Versionierung v0.0.x für frühe Iterationen (konkrete Regeln bei Implementierungsstart festlegen), nachvollziehbare Tags und klare Änderungen. Keine öffentliche Veröffentlichung ohne Absprache. Dokumente Deutsch, Code/File Names Englisch. Änderungen von Requirements nicht löschen, sondern Status/Entscheidung nachvollziehbar aktualisieren. Open Questions sind bewusst aufgeschobene Entscheidungen.

Zukünftig Skripte passend zu Windows/VS Code: setup.ps1, build.ps1, test.ps1, run-client.ps1, run-server.ps1, package.ps1 (noch nicht vorhanden); gepinnte SDK-/Package-Versionen, reproduzierbarer Build, klare Anweisungen. Lizenz und Abhängigkeitslizenzen vor öffentlichem Repo/Distribution klären. Wenn Steam später gewünscht, optionale Layer für Lobby/Relay/Cloud/Workshop/Achievements; Spielstart ohne Steam muss möglich bleiben. Keine Zeitversprechen ohne Evidenz.

**Versionsvorschlag ab 00.4:** v0.0.6 (Spezifikation), v0.1.0–v0.1.3 (Foundation-Tranchen), folgende Phase minor, Unteriteration patch, kein eingefrorener Kompatibilitätsvertrag. [Engineering](../specification/06_ENGINEERING.md). Code-Lizenz Apache-2.0 ab v0.0.6; weitere Rechte/Veröffentlichung separat.

**v0.1.0:** Root-Solution, scopes src/tests, SDK-pinned, PowerShell-Wrapper für Build/Test/CLI, T09 headless self-contained plus Source-Packaging. Native Testcommand in Root-README; experimentelle Tools getrennt.

**01.2:** produktive World-/Lifecycle-Tests sind Teil derselben SD2.Tests-Suite; `--ecs` ist neuer CLI-Smoke, `--demo` prüft weiterhin 01.1. Nutzer bestätigte 01.1 Windows-Smoke. Vollständiges Repo mit exakt gepinnten Arch-/RID-Locks und Drittanbieter-Notices, keine öffentlichen Mod-APIs.

**01.3:** `--sim` ist neuer CLI-Smoke; `--sim --seed 99` alternatives Sample, alte `--ecs`/`--demo` weiterhin identisch. Native Test-Suite plus unabhängiger Python-Oracle für kleine Golden-Fixture (kein Produktionsdependency). F17–F20 erst 01.4.

**01.4:** Headless-CLI `--validate` für neuen Smoke; Hashvergleich und synthetischer Benchmark getrennt ausführbar, `--bench --json` für Rohsamples. `Run Demo.cmd` startet dies. Unabhängige Python-Skripte im Ergebnisordner optional zur Diagnose, kein Produktionsdependency. [Bericht 01.4](implementation/PHASE_014_VALIDATION.md).
