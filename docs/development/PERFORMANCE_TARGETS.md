# Vorläufige Performanceziele

REQ-PERF-001–002, REQ-SIM-002. Nutzer hat ausdrücklich als Diskussionsgrundlage gewählt: 4096 × 4096 Navigationsfelder, 10.000 gleichzeitig aktive Gegner, 8 menschliche Teilnehmer (Player-Anzahl kann kleiner sein). 30 TPS vorgeschlagen. Keine garantierten oder hart programmierten Limits. T02 v0.0.1 misst eine isolierte ECS-Last mit 17.509 Entities, 10.000 Gegnern und 5.000 Projektilen; siehe [T02](evaluation/T02_ECS.md). T03/T04: [Determinismus](evaluation/T03_DETERMINISM.md) und [Navigation](evaluation/T04_NAVIGATION.md), 4096² vollständig erzeugt, globale valide Build-Prüfung ca. 230 ms, 208 MiB Core-Arrays, isolierte 512² Region ca. 1,64 ms; dichte Spatial Range-Abfragen ebenfalls > Tickbudget. [T06 Netzwerk](evaluation/T06_NETWORK.md) 8 TCP-Loopback-Clients/128 Start-Agenten: 60 baseline Ticks ca. 3,00 ms median Collect→letzter Hash, 2 × 50ms injizierter App-Delay ca. 108 ms, keine echte WAN-Messung, per-client ~301 B outbound/~189 B inbound pro Tick (dieser JSON-Test, ohne Snapshot/Protokollheader). Input Delay/Pipelining offen. Keine integrierte Spiellast, kein Nachweis 30 TPS im fertigen Spiel. [T07/T08](evaluation/T07_RENDERING.md): synthetische 4096² mit 1k/10k/50k, 10k Full-Map-Aggregate Ø 739 Instanzen, Nahbild Ø 325 statt 10k Kandidaten; 50k Full-Scan schneller als Chunk-Iteration über gesamte Karte. CPU-Plan/Step separat, keine formale GPU/FPS-Messung auf Testhost. Nutzer meldet v0.0.4 GUI 50k synthetische Agenten fast durchgehend 60 FPS (informell, Hardware/Einstellungen unbekannt). 3×18×300 Rohsamples, keine integrierte Spiellast.

## Kartenbudget (rechnerisch)

16.777.216 Felder. Bei 1 Bit/Feld 2 MiB; 1/2/4/8/16 Byte/Feld → 16/32/64/128/256 MiB. Flow-Field-Beispiel bei 5 Byte/Feld 80 MiB pro Ziel-/Profilkombination, acht vollständige Felder 640 MiB. Kein gemessener tatsächlicher Verbrauch. 64 × 64 Chunk als Kandidat → 64 × 64 = 4096 Chunks; 32, 128, 256 Varianten testen. Weltmaßstab/Bewegungsprofile und Speicherbudgets offen.

30 TPS → ca. 33,33 ms pro simuliertem Tick im Echtzeitbetrieb; sinnvollen Headroom für Session und Renderer einplanen, konkrete Grenzwerte erst nach Baseline auf Nutzerhardware. Nicht 10.000 Total-Entities: zusätzlicher State für Gebäude, Waffen, Geschosse, Buffs, Waves etc. Skalierung über räumliche Indexe, kompakte Terrainarrays, geteilte Flow Fields, inkrementelle/hierarchische Pfade, Culling/LOD und geringe Allokation. Simulation aller Chunks auch außerhalb Sicht. Keine O(Waffen × Gegner)-Vollsuche als Standard.

## Geplante reproduzierbare Benchmarkmatrix

| Fall | Eingaben/Variation | Metriken |
|---|---|---|
| ECS/State | 1k/10k Gegner plus realistische Komponenten, Spawn/Despawn/Queries | Tickzeit p50/p95/p99, allocs, GC, RAM, Hash, IDs/Stabilität |
| Navigation | kleine/4096² Karte, Ziele/MovementProfiles, Mazing-Bau und Verkauf, Engstellen | Full/inkrementelle Computezeit, Cache-Speicher, Bauvalidator p95, Korrektheit |
| Combat | viele Waffen/Projektile/Auren, statische und mobile | Tickzeit, Query-Kandidaten, Treffer-/Eventverarbeitung |
| Snapshot/Replay | State+Rules, viele Commands, Save/Load | Bytes, Lade-/Schreibzeit, Reconstruct/Hash-Verifikation |
| Multiplayer | bis 8 Participants, shared controller, variable RTT/Loss (simuliert) | Batchgrößen, Stall, Command-to-apply, Desync, Reconnect |
| Frontend | Nah-/Gesamtkarte, 10k sichtbare Gegner, Zoom/Selection | FPS/Framezeit, Draw Calls, CPU/GPU, RAM/VRAM |
| Automation | zahlreiche Regeln/Queries (später) | Instruktions-/Query-Budget, Tickzeit, deterministic errors |

Baseline Hardware: OS, CPU, RAM, GPU, Treiber/.NET/Godot-/Engine-Version, Build-Konfiguration, Testdauer, Warm-up, Seed und Datensatz notieren. Benchmark-Tickzeit ohne Render getrennt von FPS, Debug/Release getrennt. Korrektheit vor Durchsatz. Nutzerhardware noch erfragen, wenn Tests anstehen.

**00.4:** [Engineering-Vertrag](../specification/06_ENGINEERING.md) konkretisiert workload gates. Keine feste TPS/FPS-Garantie; 30 TPS Kandidat, Nutzerzielwerte 4096²/10k/8 vorläufig. v0.0.5 Launch bestätigt, keine neue Messung.

## Produktiver Foundation-Step 01.4

[Messbericht und Rohsamples](implementation/PHASE_014_VALIDATION.md): 1k/10k bewegte generische Agents plus 7–9 relationale Entities, echte Commands/Movement/Frame/Hash. 3×300 Samples nach je 90 Warmup, Release Linux x64; 10k vor/nach Streaming-Hash p50 8,54/5,78ms, p95 17,60/11,53ms, p99 28,46/15,10ms; 6,08/1,90 MB managed Thread-Allokationen je Tick. 0/900 optimierte 10k-Messwerte >33,33ms, 1k weiterhin ein Ausreißer. Keine Garantie, keine 4096² Navigation oder Kampf; Restallokationen, größere Replays, realistische Query-/Combat-/Terrainlast und Nutzerhardware später. Kein vorgeschriebener FPS/TPS-Grenzwert.

**Nutzer-Windows v0.1.3:** 1k p50/p95/p99 0,836/2,252/2,800 ms; 10k 4,077/5,649/6,023 ms (max 6,272 ms, 1,90 MB/Tick, Peak WS 81,8 MiB). [Originalmessung](../../experiments/results/PHASE-014/windows-user-output.txt). Synthetische Fixture, keine integrierte 4096²/10k-Gegner/8-Teilnehmer-Garantie.
