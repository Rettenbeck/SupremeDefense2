# Changelog

## v0.3.0 – 2026-12-23

- Phase 03.1: neuer produktiver SD2.Client (Godot 4.8 .NET) und SD2.Presentation; keine separate Toy-Simulation. Echte LocalSession, committed frames, stable ID, interpolierte Darstellung, MultiMesh/Culling/LOD, Strategic Zoom/Pause/Restart, einfache Auswahl/Telemetrie.
- 600 Ticks, 1024 bewegte Fixture-Entities, 18 Türme/Quellen plus 3 Deploys und ein Ressourcenreject. Headless-Direktbatches vs Godot-Session: 601/601 identische Hashes; Callback-Smoke bei 30/120 fixed render FPS. 301 Tests Debug/Release.
- v0.2.3 Nutzer-Windows-Abnahme inklusive Manipulation bestätigt; neuer 03.1 Windows-GUI-Test offen. Kein Gameplay/echtes Terrain/Multiplayer/komplexer Inspector vorgezogen. Nächste 03.2.

## v0.2.3 – 2026-12-22

- Phase 02.4: ReplayRecorder/ReplayLog/ReplayPlayer/ReplayCodec/ReplayFiles in SD2.Persistence; vollständiger Start-Snapshot, explizite Command-Codecs, lückenlose committed Tick-Batches inkl. leere/Gameplay-Reject, endTick und Hash jeder Grenze.
- Produktions-Simulation unverändert; Full- und Save-Start-Replay mit 601/384 Grenzen, gleicher Endhash; vier frische Prozesse und Python-Oracle, präzise Desync-Diagnose, Rules-Extraktion ohne Wiedergabe. 296 Tests je Konfiguration, 42 historische Regressionstests.
- Nutzer v0.2.2 Windows und GitHub bestätigt. v0.2.3 Windows-Abnahme offen. Nächste Phase 03.1 produktiver Godot-Client.

## v0.2.2 – 2026-12-22

- Phase 02.3: vollständig fortsetzbarer MatchCheckpoint, SD2.Persistence/JSON v1, explizite Component-Codecs, eingebettete Effective Rules, strikte Restore- und Hashprüfung, staged Save und Rules-Extraktion.
- Neue Session-Epoche mit freier Neubelegung; Pause/ungefrorene Requests/Client-Sequence bleiben außerhalb. 601/601 v3, 384/384 legacy Fortsetzungsgrenzen, unabhängiger Python-Oracle; 257 Tests je Debug/Release.
- Nutzer v0.2.1 Windows bestätigt. v0.2.2 Windows-Abnahme offen. Nächste Phase 02.4 Replay.

## v0.2.1 – 2026-12-21

- Phase 02.2: SD2.Session mit Participant-/Player-Zuordnung (shared Player), trusted local Admission/Seq/next Tick, versiegelten Batches, globaler Pause an Grenze; Gameplay-Reject separat.
- Rules core:wallet/core:deploy, tatsächliche Arch-Wallet, immutable ResourceAmounts, Owner/Team/Enemy/AnyPlayer, Actor-Payer; atomarer Mehrressourcen-Kostenplan und hierarchische Spawn-Planung.
- StateHash v3 für Command-Matches inkl. Wallet; v1/v2 unverändert. --session-demo mit direkt wieder ausgeführten Batches über 600 Ticks und unabhängigem Python-Oracle.
- Nutzer v0.2.0 Windows vollständig bestätigt und Custom-Rules ausprobiert. v0.2.1 Windows-Abnahme offen. Nächste Phase 02.3 Snapshot/Restore, kein Netzwerk/Gameplay/Replay-Dateiformat vorgezogen.

## v0.2.0 – 2026-12-20

- Phase 02.1: immutable SD2.Rules (embedded defaults + schema, strict JSON, ordered merge, typed Registry/Referenzen/Graph-Validierung, normalisierter SHA-256 und Pretty-Export).
- DefinitionBootstrap im echten ECS; DefinitionId pro Entity, Parent/Ownership getrennt, State-Hash v2 bindet Rules und Definitions; 01.x v1-Hash bytegleich.
- CLI --rules-demo/check/export/schema/run; 164/164 Tests je Debug/Release, 31/31 Roundtrip-Ticks und unabhängiger Python-Oracle, keine neue NuGet-Abhängigkeit.
- Nutzer v0.1.3 Windows bestätigt inkl. Hashes und 10k p95 5,649 ms. v0.2.0 Windows-Praxistest offen; nächste Phase 02.2 lokale Session/Commands, keine Save-/Replay-/Mod-/Gameplay-Implementierung.

## v0.1.3 – 2026-12-20

- Phase 01.4: vollständige S0–S600 Hashketten mit umgekehrtem Insert, zwei Seeds, interleaved Worlds, Debug/Release und frischen Prozessen; unabhängiger Python-Oracle für vier Last-/Determinismus-Fixtures. Gezielte Abweichung bei Tick 31, exakter Feld-Diff.
- Reproduzierbare 1k/10k-Benchmarks des produktiven Loops, warmup + 300 Steps, dreifach vor/nach Optimierung; unveränderter kanonischer SHA-256 v1 Stream in 16 KiB Blöcken, Dump ohne Bytepuffer. 10k 6,08 → 1,90 MB Thread-Allokationen/Tick, p95 17,60 → 11,53ms (Linux, synthetisch).
- Neue CLI --verify, --chain, --bench, --validate; Run Demo.cmd startet --validate. 118/118 Unit-Tests, keine neue Package-Version, alte CLI-Ausgaben identisch. v0.1.2 Windows-Praxistest vollständig bestätigt.
- Foundation lokal abgeschlossen, neue Windows-Nutzerabnahme offen; nächste Phase 02.1 Rules (v0.2.0), kein Gameplay/Rules/Save/Replay vorgezogen.

## v0.1.2 – 2026-12-20

- Phase 01.3: SimulationMatch mit privater World und immutable Frame, fester next-Tick Batch-Vertrag, typed Sample-Commands DeployMarker/RemoveMarker, ownership permission, deterministische validate-plan-apply Sequenz, PCG32 plan copy.
- MotionState mit per-axis signed RateAccumulator rest, Arch Movement, Echo-intents erst t+1, revalidation; last committed frame/fault-stop.
- CanonicalState SHA-256 schema v1 mit expliziter LE/string/type/field encoding, Field Dump/Diff, independent Python oracle (Seeds 42/99), 104/104 Tests je Debug/Release.
- Neues Headless-Szenario --sim, alte --ecs und --demo exakt unverändert; Windows-Praxistest v0.1.1 vom Nutzer bestätigt. Keine Rules/Save/Replay/Session/Gameplay. Nächster Meilenstein 01.4 F17–F20.

## v0.1.1 – 2026-12-20

- Phase 01.2 ECS Foundation: produktive SD2.Simulation mit Arch 3.2.0 und stabiler world-lokaler ID-Vergabe, explicit-ID-Restore, typed relation/position components, Parent-Wald, reverse indices, deterministic child-first cascade. Ownership/Team/Target und historischer SourceSnapshot separat.
- Deferred Spawn/Destroy während Query; commit sortiert nach Source-ID/Sequenz, invalid intent reject, callback failure discards queue. 86/86 Unit-Tests je Debug/Release.
- Neues Headless-Szenario --ecs, altes --demo unverändert; Windows-Praxistest v0.1.0 vom Nutzer bestätigt. Third-party ECS-Lizenz-/Notice-Inventar, lockfiles, self-contained packaging. Keine Tick-/Command-/Hash-Pipeline, kein Gameplay.
- Nächste Iteration 01.3 F12–F16.

## v0.1.0 – 2026-12-20

- Phase 01.1: erster produktiver C#-Core und Headless CLI. Fixed6, Vec2/GridBounds, EntityId/Tick, RateAccumulator, PCG32 mit expliziter numerischer/Rest-/Stream-Semantik.
- Klassische Root-Solution, scoped production props, xUnit v3 4.0.4 (native Runner), portable/RID Lockfiles, PowerShell-Wrapper. 73/73 Tests je Debug/Release, 42/42 historische Regression. MTP CLI in Sandbox IPC-beschränkt.
- Headless Self-contained Packaging mit Runtime-/Notice-/Binary-Prüfung, separater Source-ZIP. Keine neue Rendering-Demo, keine World oder Gameplay.
- Nächster Schritt 01.2 ECS und Lifecycle F07–F11.

## v0.0.6 – 2026-12-19

- Phase 00.4: technische Spezifikation aus T01–T09, Modul-/Dependencygraph, Entity-/Lifecycle-/Tick-/Command-/Hashverträge, Subsystemgrenzen und priorisierte Phase-01-Gates F01–F20. Alle 119 Anforderungs-IDs zugeordnet.
- Nutzer bestätigt erfolgreichen Windows-Run des v0.0.5-Rendering-Labs sowie Apache-2.0 als Lizenz für eigenen Programmcode. Root LICENSE, Lizenzumfang, ADR 0011; zukünftige Exporte kopieren eigene Lizenztexte. Keine öffentliche Veröffentlichung oder Steam-Integration.
- Historische Vorschlags-ADRs konsolidiert (ADR 0010 als Arbeitsbaseline), offene Gameplay-/skalierungs-/format-/sicherheitsrelevante Entscheidungen erhalten. Keine produktive Engine oder neuer Rendering-Export.
- Dokumentationskorrektur SDK 10.0.405 (vorher zwei Tippfehler 10.0.505); Phase 01.1 als nächstes.

## v0.0.5 – 2026-12-19

- T09: Godot .NET Release-Exports Windows x64 und Linux x64, separate RID-Lockfiles, pinned .NET 10.0.16 runtime, richtige .sln und Presets.
- Dependency-freies C#-Release-Tool: saubere Git-Revisionsbasis, Export-/Payload-/Hashprüfung, ZIP-Manifeste, Source-Clone mit Historie, Negativtests, NuGet-Inventar.
- Linux exportiertes Lab im Headless-Smoke ausgeführt, Windows-Export statisch geprüft; Nutzer bestätigt GUI v0.0.4 mit 50k synthetischen Agenten fast 60 FPS. Kein integrierter Gameplay-/Benchmarknachweis.
- Vollständige T08-Regression 42/42. Lizenzvergleich, Third-party-Notices, Steam- und CI-Plan, ADR 0009. Projektlizenz und Windows-Run des Release-Exports offen.
- 00.3 Experimente vollständig durchgeführt; als nächstes 00.4 technische Spezifikation.

## v0.0.4 – 2026-12-19

- T07 Godot Rendering Lab: 4096² synthetische Welt mit 1k/10k/50k Agenten, Cursorzoom, Pan, Overview, LOD, read-only Einzelinspektor, Pause und Live-Telemetrie; MultiMesh bulk vs. per-instance, adaptive Sichtbarkeitsplanung. Keine Gameplay-Engine.
- 180 Culling-Oraclefälle, Camera-Mathematik, Aggregation/Selection und identische Simulationshashes, Godot-Headless-Smoketest aller Lastvarianten; GUI/GPU/Windows weiterhin offen.
- T08 unabhängiger C#-Prozessrunner, 42 Prüfschritte in Debug/Release inklusive aller bisherigen Probes, Exit/Marker/Hash, Timeout/Negativselftest, JSON/JUnit und Logs. 3×18×300 CPU-Samples, separates Benchmarkformat.
- ADR 0007/0008 als Vorschläge, CI-Plan, Start-/Testskripte, vollständiger Repo-Stand; Lizenz/Distribution noch offen. Nächste Iteration T09.

## v0.0.3 – 2026-12-19

- T05 eingebettete Default Rules, geordnete Teilpatches/Ersetzung/Löschung, semantische Validierung, stabile IDs/Capabilities, JSON Schema, verlustfreie Zahlstrings und Rules-Hash.
- Unabhängige C#-Mod-DLL registriert eigenen Arch-Component-Typ inkl. Tick-Logik; Snapshot-/Replay-Roundtrip mit Manifest, Hash-/Versions-/Dependency-Negativtests und data-only Rules-Extraktion.
- T06 drei 8-Peer-Startvarianten und erneute Session mit neuen 8 Clients über echte TCP-Loopback-Sockets, Shared-Player-Ausgaben/Rechte/Deduplikation, globaler Pause, Save bei 60 und Replay bis 120; künstliche Delay/Drop/Retry- und virtuelle Loss/Reorder-Probes, gezielter Desync-Diff.
- 2 × 50ms künstliche Verzögerung/Tick überschreitet Tickbudget; Produktions-Pipelining/Input Delay, Auth/TLS/NAT/Discovery/Rejoin offen. Kein echter WAN-Test, keine Mod-Welt über T06.
- Neue ADR-Vorschläge 0005/0006, echte JSON-Fixtures, Testskript und Logs; keine Produktionsengine, keine finale Lizenzentscheidung. Nächste Iteration T07 Rendering und T08 Tests/Benchmarks, T09 danach.

## v0.0.2 – 2026-12-18

- Nutzerfreigabe für Runtime/Godot/ECS nach T01/T02 dokumentiert; Windows-Gate weiterhin offen.
- T03 Fixed-Point- und PCG32-Tests, Arch-Command-/Bewegungs-/RNG-Probe, Hashkette 600 Ticks, Snapshot bei 217, Replay auch aus zweitem Prozess, Desync-Pfad und Beispiel-JSONs.
- T04 BFS/Flow Fields, A*, Fixed Route, atomare Blockadeprüfung/aktive Endpunkte und Verkauf; räumlicher Index mit Range-/Nearest-Oracle. 4096²/10k-Bewegung, regional begrenzte Fields und dichte Zielqueries gemessen. Große globale Rebuilds > Tickbudget; keine Garantie.
- ADR 0003/0004 als Vorschläge; Messprotokolle, Anleitung, Testskript. Kein Produktionsspiel, Windows-Validierung oder neue Lizenz. Nächste Teiliteration T05 Rules/Serialisierung/Mods und T06 Netzwerk.

## v0.0.1 – 2026-12-18

- T01/T02 technische Recherche mit offiziellen Quellen und ADR-Vorschlägen; Empfehlung .NET 10 LTS, C# 14, Godot 4.8 .NET, Arch 3.2.0.
- Eigenständige net10.0-Probe speist CLI und Godot, eingebettetes JSON, gleiche Fingerprints inklusive Arch; Linux-Headless tatsächlich ausgeführt, Windows CLI Cross-Publish erfolgreich (nicht gestartet).
- Vergleichsprobe mit vier ECS-Backends, 17.509 Entities, drei Messläufen, kanonischen Zustands-/DTO-Roundtrip-Checks, Ownership/Parent-Test; separate DLL-Registrierungsprüfung.
- NuGet-/SDK-Pins, Quellcode, Logs und Reproduktionsanleitung, optionaler Windows-PowerShell-Test.
- Keine Spielengine, Grafik-/Windows-Export-/Gesamtspielprüfung, keine Lizenzentscheidung. Nächster Teil: T03/T04, Nutzerfeedback zu T01/T02.

## v0.0.0 – 2026-12-16

### Hinzugefügt
- Initiales, ausschließlich dokumentarisches Git-Repository.
- Konsolidierte Vision, Anforderungen mit stabilen IDs, Entscheidungen, Begriffe, offene Fragen und Risiken.
- Fachkonzepte für Gameplay, ECS/Rules/Determinismus, Navigation, Netzwerk, Persistenz, Modding, Frontend, Automatisierung und Statistiken.
- Revisions- und Testworkflow, Performanceziele, Roadmap, technische Evaluierungsaufgaben und Protokollvorlage für ADRs.

### Nicht enthalten
- Kein Spielquellcode, keine ausführbare Anwendung, keine installierten .NET-/Godot-Abhängigkeiten.
- Keine entschiedene Lizenz, keine öffentliche Veröffentlichung, keine verifizierten Bibliotheksversionen.
- Keine nachgewiesenen Performancewerte oder Runtime-Tests.

### Nächste Iteration
Phase 00.3: T01 (C#/.NET/Godot) und T02 (ECS) beginnen; Ergebnisse und Prototypnachweise in der Dokumentation festhalten.
