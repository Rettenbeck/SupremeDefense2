# Phase 00.3 – Technischer Evaluierungsplan

Status: AUSSTEHEND. v0.0.0 dokumentiert Fragen/Kandidaten, keine aktuellen Versionsrecherchen, Benchmarks oder ausgewählten Pakete. Keine Quellen-/Versionsangaben erfinden; offizielle Docs, Release Notes, Lizenztexte und konkrete Smoke Tests mit Datum/Version/Umgebung prüfen. Ergebnisse unter `docs/development/evaluation/` (erst bei tatsächlicher Bearbeitung) und in ADRs dokumentieren. T01/T02 zuerst, weil Schnittstellen/Runtime von ihnen abhängen.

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

## Jede Evaluation

Problem/Anforderungen (IDs), Alternativen, aktuelle belegte Fakten mit URL/Datum/Version, Risiken, Smoke-/Benchmark-Setup (Hardware/OS/Build/Ticks/Seed), konkrete Ergebnisse plus Grenzen, Empfehlung und Reversibilität, Entscheidungsbedarf. Relevante Bibliotheks-Release-Fakten vor Implementierung aktuell verifizieren. Kein Produktionstool allein wegen Featureliste wählen. Kleiner technischer Spike ist erlaubt nach Scope-Abstimmung, aber nicht mit fertiger Gameplay-Engine gleichsetzen.

## Exit 00.3 → 00.4

T01/T02 einschließlich entscheidender Integrationstests zuerst; weitere Pakete in sinnvollen Teiliterationen. Kritische Entscheidungen ausreichend belegt oder als ausdrücklich offene Risiken festgehalten. ADRs für Sprache/Runtime/Frontend, ECS, Determinismus, Persistenz/Rules, Netzwerk/Modding, Navigation, Build/Lizenz (falls freigegeben). Nutzer kann technische Richtung prüfen. Erst 00.4 die verbindliche Spezifikation und 01.0 die Produktionsimplementierung beginnen.
