# Phase 00.3 – Technischer Evaluierungsplan

Status: **00.3.1–00.3.5 durchgeführt (v0.0.5), 00.4 konsolidiert (v0.0.6)**. T01/T02-Basis (.NET 10/C#14, Godot 4.8 .NET, Arch 3.2.0) vom Nutzer akzeptiert; Windows-Rendering v0.0.5 vom Nutzer gestartet, weitere Windows-Gates offen. T03–T06 als konkrete Spikes/ADRs untersucht, Vorschläge (kein finaler produktiver Commit). [T01](evaluation/T01_RUNTIME_AND_GODOT.md), [T02](evaluation/T02_ECS.md), [T03](evaluation/T03_DETERMINISM.md), [T04](evaluation/T04_NAVIGATION.md), [T05](evaluation/T05_RULES_MODDING.md), [T06](evaluation/T06_NETWORK.md). [T07](evaluation/T07_RENDERING.md) und [T08](evaluation/T08_TEST_BENCHMARKS.md) CPU-/Headless- und Prozessprobes ausgeführt. T09 durchgeführt; keine Implementierungs- oder Performancegarantie.

| Paket | Kandidaten / Frage | Nachweis bzw. Entscheidungskriterium |
|---|---|---|
| T01 Runtime/Godot | C#, passende .NET-LTS, Godot .NET; Alternative MonoGame, Raylib-cs, Unity (nur funktionale Alternative) | Offizielle Support-/Kompatibilitätsmatrix, Lizenz, Windows x64/VS Code, kleine unabhängige Core-Library + Godot-Client-Referenz und Headless Test/Export; Versionen pinnen. |
| T02 ECS | Arch, Friflo.Engine.ECS, Flecs C# und kleine Eigenlösung | Repräsentativer Spawn/Despawn/Component Query, ID/Parent/Ownership, deterministische Iteration, dynamische Typregistrierung, serialisierbare Daten, allokationen/RAM/Tickzeit, Lizenz/Interop/Build. |
| T03 Determinismus | eigene Fixed-Point oder passende Bibliothek, RNG, System-Order, State Hash | Worst-Case Integerbereiche/Rundungen, reproduzierbarer Tick/Replay/Save-Load, deterministische Query/Parallel-Mutationen; 30 TPS als Kandidat. |
| T04 Navigation/Spatial Index | Grid, BFS/Dijkstra Flow Fields, A*, Chunks/Region-Portale, uniformer spatial index | 4096²/10k-Zielkorridor messen, Repath/Bauserien, mehrere Profile/Goals, aktive Gegner nicht einschließen, fixed route. |
| T05 Rules/Serialisierung/Mods | System.Text.Json vs. Alternativen, JSON Schema/Patchsemantik, Type Registry, AssemblyLoadContext/Harmony | eingebetteter Default/Export, Patch/Löschung, Validierung/Hash, Snapshot/Roundtrip mit registriertem Typ, Mods/Manifest/Vertrauen, UI-Metadaten. |
| T06 Netzwerk | serverkoordiniertes Lockstep vs. State Sync/hybrid; Transport, LAN Discovery, Steam später | zwei headless Instanzen, tick-batches/hash, shared Player, Pause, Save/Rejoin-Prototyp; RTT/Loss/NAT/Sicherheit/Dependencies/Lizenz. |
| T07 Rendering | Godot 2D batch/instancing, kamera, LOD | separate Grafik/Sim, strategic zoom volle Karte, Skalierung und realistische Last, kein Node-per-projectile-Zwang, Windows-Export. |
| T08 Test/Benchmarks | xUnit/NUnit u. a., BenchmarkDotNet oder eigene Harness/Profiler | reproducible fixture, Testreports, Debug/Release, Desync-Diff, CPU/RAM-Messwerte, CI-Plan. |
| T09 Build/Lizenz | MIT/Apache-2.0 als Vorschläge, GPL/MPL als Alternativen; Windows/VS Code, Git, SDK lock, Steam optional | Nutzerzustimmung Lizenz, Third-party-Compliance, reproduzierbarer Build/Packaging, getestete Startanleitung, Artefakte. |

## Aktueller Evidenzstatus

- T01: SDK+Godot .NET 4.8+Arch Core-Integration tatsächlich bestanden, identischer Hash im .NET CLI/Godot headless; Windows CLI Cross-Publish ja; T01 selbst kein Windows-Run/Export, spätere T09 Render-Lab-Verifikation siehe unten.
- T02: vier Kandidaten kompiliert/ausgeführt, 3 Messläufe, gleiche Snapshot-/Fortsetzungshashes, Mod-DLL-Tests; tatsächliche Komplettspiel- und Speicherlast offen; Basis akzeptiert.
- T03: PCG-/FixedPoint-/Reste-Tests, 600-Tick-Hashkette, gespeichertes JSON und separater Replayprozess. Windows, komplexe Rules/Mods, Threads und vollständige Integration offen.
- T04: 768 BFS-/88 A*-Oraclefälle, Build/Active/FixedRoute/Spatial; 4096² und 10k Agenten, globale Rebuilds und dichte Range-Abfragen überschreiten Tickbudget. Isolierte Regionen günstig, keine allgemeine Hierarchie oder Clearance.
- T05: Default eingebettet/patch/strict validator/JSON Schema, namespaced Component Registry, unabhängige DLL mit State+Tick, Snapshot/Replay/Rule-Extract; 64-bit Strings. Keine komplette Mod-API/Trust/Dependencies/geschützte Runtime.
- T06: 8 separate TCP-Loopback-Prozesse, Hash/Batches/Rechte/Pause/Neulobby, künstliche App-Delay/Drop und virtuelles Loss/Reordering, separate Replay-Prüfung; per-tick Barrier bei 2×50ms > Tickbudget, Input Delay/Pipeline/realer LAN/WAN/Windows/Mod-Integration offen.
- T07: 4096² synthetisches Model, 1k/10k/50k, 180 Oraclefälle, Zoom/Selection/LOD/Godot MultiMesh headless. Nutzer-GUI v0.0.4 erfolgreich; formale GPU-Messung und echte integrierte Last offen.
- T08: .NET Harness über T01–T07, 42 Schritte Debug/Release, Process Fail/marker/timeout, JSON/JUnit und 3×18×300 CPU-Samples. CI-/Unitframework-/Windows-Gates offen.
- T09: Windows-x64-Cross-Export und tatsächlicher Linux-Release-Headless-Smoke, Hash/Datei-/Manifestprüfung, 42/42 Regression, Lizenzinventar 16 NuGets, Steam-Konzept. Windows-Run v0.0.5 und Apache-2.0 für Code vom Nutzer bestätigt; vollständige Compliance und CI offen. [T09-Bericht](evaluation/T09_BUILD_DISTRIBUTION.md). 00.4 [Spezifikation](../specification/README.md), nächster Schritt 01.1.

## Jede Evaluation

Problem/Anforderungen (IDs), Alternativen, aktuelle belegte Fakten mit URL/Datum/Version, Risiken, Smoke-/Benchmark-Setup (Hardware/OS/Build/Ticks/Seed), konkrete Ergebnisse plus Grenzen, Empfehlung und Reversibilität, Entscheidungsbedarf. Relevante Bibliotheks-Release-Fakten vor Implementierung aktuell verifizieren. Kein Produktionstool allein wegen Featureliste wählen. Kleiner technischer Spike ist erlaubt nach Scope-Abstimmung, aber nicht mit fertiger Gameplay-Engine gleichsetzen.

## Exit 00.3 → 00.4

T01/T02 einschließlich entscheidender Integrationstests zuerst; weitere Pakete in sinnvollen Teiliterationen. Kritische Entscheidungen ausreichend belegt oder als ausdrücklich offene Risiken festgehalten. ADRs für Sprache/Runtime/Frontend, ECS, Determinismus, Persistenz/Rules, Netzwerk/Modding, Navigation, Build/Lizenz (falls freigegeben). Nutzer kann technische Richtung prüfen. Erst 00.4 die verbindliche Spezifikation und 01.0 die Produktionsimplementierung beginnen.
