# Teststrategie und Verifikation

REQ-TEST-001–002. In v0.0.5 gibt es keine Produktionsspielengine. Technische T01–T09-Tests laufen: [Anleitung](../../experiments/README.md); .NET/Godot-Arch-Integration, DTO-Snapshot/Fortsetzungs-/Query-/Mod-Probes ausgeführt. T03: 600 Tickhashes, Snapshot bei 217, unabhängiger Replayprozess, Diff, PCG/Rate-Rechenrest, Command-Rechte. T04: BFS/A*-Oracle, Build-Transaktionen, Fixed Route, kontinuierliche Bewegung, 4096² und Spatial-Oracle, drei Messprozesse. T05: Rules-Patch/Schema/Numerik, dynamische Mod-Component, Snapshot/Replay/Extract, Negativtests. T06: echte 8 TCP-Loopback-Clients, virtuelle/app-fault tests, Pause/Save-Neubelegung, separater Replayprozess/Desync, Framesize/Mismatch. Keine produktiven Komponenten. Windows-GUI v0.0.4 vom Nutzer bestätigt, T09 Win64-Cross-Export validiert, dessen Windows-Run und Produktions-Gameplay nicht geprüft. T07 CPU-Oracle 180 Fälle und Godot-Headless-API-Smoke 1k/10k/50k. T08 plattformneutraler CLI-Prozessrunner: 42 Schritte in Debug und Release, Selftest für fehlenden Marker/Exit/Timeout, JSON/JUnit, Rohsamples und Hash. xUnit für Produkt-Unit-Tests und BenchmarkDotNet für isolierte Microbenchmarks Kandidaten, noch nicht installiert/verifiziert; keine externe CI. [CI-Plan](CI_PLAN.md), [T08](evaluation/T08_TEST_BENCHMARKS.md). Automatisierte Tests Headless; Nutzer testet reale Windows-Version und Gameplay.

## Geplante Akzeptanzfälle

| Zuordnung | Prüfabsicht |
|---|---|
| REQ-ECS-002–003 | Parent-Zyklen ablehnen, Turm-Löschung entfernt Waffen, fliegendes Geschoss bleibt, Owner-Transfer behält Child-Beziehung |
| REQ-SIM-001–006 | gleicher Seed/Rules/Batch über N Ticks ergibt gleiche Hashes, Save-Load an mehreren Ticks und Replay identisch; FPS/Thread-Reihenfolge ohne Sim-Einfluss |
| REQ-CMD-001–004 | unberechtigte/falsch parametrierte Commands keine Writes; gleichzeitige Ausgaben deterministisch, gegnerische/teamweite Ability nach Permission |
| REQ-RULE-001–004 | eingebaute Rules ohne externe Datei, Export/Import gleich, ordered patch/array/remove, ungültige Referenz klarer Fehler, gleiche Semantik gleicher Hash |
| REQ-NAV-001–003 | Mazing reroute, illegale Blockade auch aktiver Gegner ablehnen, Fixed Route unversperrbar, überlappende Gegner bewegen sich |
| REQ-WAVE-001–006 | Zielankunft Schaden+Despawn ohne Reward, vier Wave-Modi inkl. Overflow/Ready, feste Runden/Endbedingung |
| REQ-BUILD-001–009 | Raster/Footprint, Bauzonen/Phase, Queue seriell, volles Lager, ungültige Placement kein Verbrauch |
| REQ-COMBAT-001–005 | mehrere Waffen, freischaltbare Prios, Projectile blockiert, kein Friendly Fire, Resistenz/Schild-Reihenfolge |
| REQ-ECO-001–006 | Kill-Belohnung Last Hit/Team Split, Capacity/Flow/Rundungsrest, Vollkosten, Unterversorgung gemäß späterem Beschluss |
| REQ-NET-001–004 | offline und mehrere Clients mit gleichen Batches/Hashes, gemeinsam gesteuerter Player, Pause, Save-Neubesetzung |
| REQ-SAVE-001–005 | vollständig persistieren, Rules extrahieren, Replay abspielen, version/Mod-Mismatch klar ablehnen |
| REQ-UI-001–004 | praktischer Zoom bis Map, Auswahl/Multiselect, stabile Slots bei Availability, Tooltip gleiche Werte wie Core |
| REQ-SEM-001–003 | technische Inkompatibilität blockiert, ungetestete Balance warnt, Tags erteilen keine Capability |
| REQ-AUTO-001–004 | Auto-Commands mit normalen Berechtigungen/Kosten; deterministisches Budget bei Zyklen, Snapshot/Replay bei laufendem Programm |

Prüfungen werden erst mit den entsprechenden Features aktiviert; offene Details nicht unbemerkt als verbindliche Testannahmen festlegen. Jede Implementierungsiteration enthält passende Unit-/Integrationstests, deterministische Fixtures/Hashes, Regressionen und ggf. Benchmarks. Nutzer erhält einfache, reproduzierbare Testschritte mit erwartetem Ergebnis, bekannte Einschränkungen und genaue Testumgebung. Fehlgeschlagene oder nicht ausführbare Tests klar dokumentieren. CI für Build/Test/Package nach Evaluierung. Kein positiver Windows-Laufzeitnachweis, wenn nur Linux/Headless getestet wurde.

T09 ergänzt Package-/Manifest-Negativtests (fünf manipulierte Archive abgelehnt), echte Exporte mit Log- und Payload-Checks, Linux-Release-Smoke und sauber getaggten Source-Clone. 42/42 T08 Release-Regression. [T09](evaluation/T09_BUILD_DISTRIBUTION.md).

**00.4:** Neue [Akzeptanzkriterien F01–F20](../specification/04_IMPLEMENTATION_PLAN.md) für produktive Foundation. Noch kein Produktionscode. v0.0.5 Windows-Paket vom Nutzer erfolgreich gestartet; vollständige Windows-Automation weiterhin offen.

**v0.1.0:** Produktivsuite 73 Fälle per xUnit v3 Native Runner, Debug und Release je 73/73. 42/42 bisherige Probe-Regression. [F01–F06](implementation/PHASE_011_FOUNDATION.md). Keine Produktions-Gameplaytests. Optionales MTP / Windows IDE noch nicht validiert.

**v0.1.1:** 86 xUnit-Fälle pro Debug/Release (vorher 73), F07–F11. Isolierte Worlds, allocator/restore, 4000 tiefe Parent-Kette, transfer/cascade/history, reverse-index invariants, deferred barrier and rejection, public API checks. Nutzer bestätigte v0.1.0 Windows-Run. Details und Reports [01.2](implementation/PHASE_012_ECS.md).

**v0.1.2:** 104 xUnit-Fälle je Debug/Release, F12–F16. Full malformed-batch atomicity, typed rejected-command differential oracle, 600 ticks, signed rests, phase barrier/pending, immutable frame and fail-stop, canonical field diff and independent Python hash oracle. Zwei Seed-Ausgaben je Debug/Release pro Prozess identisch. Nutzer bestätigte v0.1.1 Windows-Smoke. [01.3](implementation/PHASE_013_SIMULATION.md).

**v0.1.3:** 118 xUnit-Fälle je Debug/Release. F17–F20 lokale Gates: `--chain` exportiert S0 bis S600; 16 separate Prozesse, 9616 Hashvergleiche mit unabhängiger Python-Referenz; `--verify` drei interleaved Worlds und kontrollierter First-Diff; `--bench [--json] [--reverse]` 90+300 Ticks 1k/10k echte SimulationMatch Agents, Hashkette jedes Falls unabhängig geprüft. Kein absolutes Timing-Gate. Alte Demos unverändert. Nutzer v0.1.2 Windows-Ausgabe exakt; neue Nutzerabnahme offen. [01.4](implementation/PHASE_014_VALIDATION.md).

**v0.2.0:** 164/164 Testfälle je Debug/Release, strict loader/merge/validation/definitions/CLI, Regeln- und State-Hashes durch unabhängigen Python-Oracle, 31/31 Ticks nach Export/Import, alte 01.x Demos/Verify bytegleich. v0.1.3 Nutzer-Windows-Abnahme positiv. [Bericht](implementation/PHASE_021_RULES.md).

**v0.2.1:** neue Session-, Permission-, Wallet-, Planungs-/Reject-/Batch-/Pause-/8-Teilnehmer-Tests; unabhängiger v3 Rules-/Hashketten-Oracle und bytegleiche CLI-Regression. Nutzer v0.2.0 Windows bestätigt. [02.2](implementation/PHASE_022_SESSION.md).

**v0.2.2:** 257/257 Tests in beiden Konfigurationen, darunter 10k-Roundtrip, drei Hashschemas, fehlerhafte Komponenten/Graph/Wallet/RNG/Pending, Dateioperationen, unbekannte Mod-/Simversion, neue Session-Belegung. Unabhängiger Python-Oracle für tatsächlichen JSON-Container und 601 Grenzen. [02.3](implementation/PHASE_023_SNAPSHOT.md).

**v0.2.3:** 296 Tests je Konfiguration, Full/Save-Start-Replay, Gameplay-Reject/Order/Legacy-Pending, strict JSON, Endtick/Sequenz/Desync, Dateioperationen. Vier frische Prozesse 1970 Vergleiche mit Python-Oracle. [02.4](implementation/PHASE_024_REPLAY.md).

**v0.3.0:** 301 Tests je Debug/Release; realer Godot-Headless-Scene-Smoke und Live-Callback-Tests bei 30/120 fixed FPS, 601/601 Hashes vs direkte Headless-Batches. Camera/Pick/Culling/LOD/Projection/Pause/Restart geprüft. Native Windows-Visualisierung bleibt Nutzer-Gate. [03.1](implementation/PHASE_031_CLIENT.md).
