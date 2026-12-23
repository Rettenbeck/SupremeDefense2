# 04 – Implementierungsplan und Akzeptanzkriterien

Notation: jedes Gate ist geplanter Nachweis, kein bereits bestandener Produktionstest. Iteration endet mit sauberem Repo/Git/Version + Testprotokoll und ggf. startbarem Binary. Keine Zeitversprechen. Unterphasen fein abstimmen; Versionsnummern als Vorschlag.

## Phase 01 – Simulation Foundation (v0.1.x)
**Ziel:** kleiner echter unabhängiger produktiver Kern, den 02 mit Rules, Commands, Persistenz erweitern kann; noch kein Tower Defense. Aufsetzen auf Erkenntnissen T01–T03, nicht deren Demos als Produktionscode kopieren. Keine Godot-, Netzwerk-, JSON-Save-, Combat-, Navigation-, Economy-, Plugin-/Steam-Abhängigkeit. Nicht alle geplanten Komponenten/Projekte anlegen.

| Teiliteration | Lieferumfang | Gate |
|---|---|---|
| 01.1 / v0.1.0 (geliefert) | produktive Solution, Core, Headless CLI, Unit-Testprojekt, Scripts/locked dependencies; EntityId/Tick/Fixed6/Vec2/RateAccumulator/PCG32; Architektur-Checks | F01–F06 |
| 01.2 / v0.1.1 (geliefert) | SD2.Simulation mit Arch; World-Factory/dispose, stable allocator/registry, typed components und Parent/Ownership/Target/Attribution, lifecycle/deferred mutations/queries; Headless-Szenario | F07–F11 |
| 01.3 / v0.1.2 (geliefert) | fester Single-writer Tick, sample marker/movement system, init/tick state, kanonischer Test-Batch + typed rejection, resource-free sample action, immutable read model/canonical hash | F12–F16 |
| 01.4 / v0.1.3 (geliefert, Nutzerabnahme bestätigt) | Repeatability/Isolation, separate Prozess-/Build-Konfiguration, Hash-Diff, Stress 10k simple Agents, automatisierte Regression und Nutzer-Headless-Run; Phase-01 Review | F17–F20 |

### Phase 01: konkrete Tests
| Gate | Nachweis (MUSS) | Req |
|---|---|---|
| F01 | sauberer Checkout, gepinntes SDK, locked restore + Release/Debug; kein Source/ProjectReference auf experiments, kein Godot/Network in Core | PROJ-002/005, SIM-005, TEST-001 |
| F02 | Fixed6 exact parse/format invariant (auch de-DE), positive/negative/0, 6 Stellen, too precise/malformed/overflow reject; checked arithmetic, Division by zero | SIM-003 |
| F03 | Multiplikation/Division trunc toward zero, Grenzwerte (Int64/Int128, validated coord bounds) und kein silent wrap | SIM-003 |
| F04 | 30 Ticks ±1.000001/s und 100/s summieren exakt, signed remainder und Restore aus Rest, 0 Rate | SIM-002/003 |
| F05 | PCG known vector, same seed+stream, distinct streams, bounded random (range + rejection), state+increment Restore, odd invalid reject; no UI stream coupling | SIM-001/004 |
| F06 | Headless CLI --help, deterministic primitive demo mit exit/marker; Cross-Platform Build-Anleitung; produktive Tests als Standardkommando | PROJ-003, SIM-005, TEST-001 |
| F07 | zwei Worlds isoliert, IDs 1... monoton, None ungültig, destroy+spawn keine Wiederverwendung; checked exhaustion; restore explicit IDs + allocator Validation | ECS-001/003/005 |
| F08 | Parent add/remove/reparent, invalid cycle/self/missing parent rejects, children cascade genau einmal stabil; no implied transform | ECS-002/003 |
| F09 | Fixture #1–#7: Transfer Tower, Weapon inherited, Projectile independent incl source snapshot, Players nicht cascaded | ECS-001/002/003 |
| F10 | Target clear/revalidate, historical source retained, duplicate ID reject, keine mutierbaren ECS handles an Session/UI; world context isoliert | ECS-002/003, SIM-005 |
| F11 | Spawn/Destroy während Query deferred an Barriere; Iterationsorder nicht Gameplayorder; invariant checks incl Arch mapping | ECS-003/005, SIM-004 |
| F12 | S0, Step B1→S1; gap/duplicate/wrong order malformed ohne Mutation; 600 committed ticks, clock/fps irrelevant; empty Batch gültig | SIM-001/002, CMD-001 |
| F13 | two Commands same data in seq order, competing sample actions deterministic first valid; unauthorized/invalid leaves state einschließlich RNG/allocator unverändert (Tick selbst ausgenommen), reason code | CMD-001/003/004, SIM-004 |
| F14 | phase-barrier structural behavior, sample spawn/step timing, pending intent only next tick; dynamic systemorder nicht wall-time | SIM-002/004 |
| F15 | immutable frame/inspection, read/poll frequency has no effect; mutation attempt impossible or detached copy | SIM-005, GFX-002 |
| F16 | state hash fields stable sort/version, known golden fixture; Änderung eines relevanten Feldes ändert Hash und zeigt field diff, render metadata irrelevant | SIM-006 |
| F17 | 2 instances same state in dissimilar ECS insertion order, 600 tick hashes (nicht nur final), different seeds intentionally differ; Debug/Release and repeat process | SIM-001/004/006, TEST-002 |
| F18 | fresh CLI processes export same hash-chain with same seed/typed inputs; actual Windows test requested, Linux automatized; no real playability claim | SIM-001/005/006, TEST-001 |
| F19 | 1k/10k synthetic ECS Agents plus relation fixture, 90 warmup + 300 step samples or documented equivalent, allocation/WS/CPU p50/p95/p99, hash correctness; no arbitrary FPS/TPS gate | PERF-001/002 |
| F20 | full regression of existing probes (scope/skips honest), clean docs IDs, package extracted+build from fresh checkout, user runnable headless artifact if feasible | PROJ-002, TEST-001/002 |

F01 test framework decision: xUnit as initial candidate after locked restore/license/test runner check; if compatibility issue use supported alternative (MSTest/NUnit or minimal explicit CLI tests) with recorded rationale. No version invented pre-restore. F07..F20 run when their tranche lands. Stop/gate before 02 if stable identities/order/invariant/hash cannot be demonstrated. Not requiring generic replay loader in 01; small fixture can bootstrap state and inputs from in-process typed data and CLI seed. Real input log/schema and production permissions follow in 02.

## Phase 02 – Rules, Commands, Persistence (v0.2.x)
| Teil | Inhalt | Kernprüfung |
|---|---|---|
| 02.1 / v0.2.0 (geliefert, Nutzerabnahme bestätigt) | embedded defaults + export, strict JSON merge/schema/registry/hash; tiny representative fixture (not final faction content) | export and re-import hash equals, 2 ordered patches, invalid/ref/duplicate/overflow rejected |
| 02.2 / v0.2.1 (Nutzer bestätigt) | local Session and typed command pipeline, permission/cost/planning, immutable data and core mechanisms needed by test fixture | same inputs offline/replay, participant/player separate, reject no partial mutations, pause at boundary |
| 02.3 / v0.2.2 (Nutzer bestätigt) | complete snapshot + restore + state hash via registered codecs, atomic file staging and extraction | initial 600 ticks, restore at 217, compare subsequent tick hashes; unsupported/missing mods, corrupt input leave prior world unaffected |
| 02.4 / v0.2.3 (lokal geliefert, Nutzerabnahme offen) | canonical replay log (full start snapshot/batches, save-start replay, debug export), schema/strict validation/tests | replay in fresh process matches each tick; Rules extracted independent of execution; replay and snapshot JSON human-readable |

Gate: use **same** production Core for all these operations, no separate T03/T05 simulation. Mod registry internal and frozen, no full Mod Manager yet. Pending command semantics as in subsystem contracts. 02 artifact CLI, optionally headless demo export. Tests across platforms and cultures; migrations not promised.

## Phase 03 – Grafik/Interaktion (v0.3.x)
- 03.1 Godot Client .NET refers to production Session/Read Model; map and primitive visual Entities from production sim. Strategic Zoom + cursor anchor + overview + pan, no duplicate toy model. Batch/culling/aggregate separate from authoritative state, Selection id stable. Gate identical hash when headless vs client for same batches; visual inspection on Windows.
- 03.2 Selection (single/multi where concrete), inspect entities including nonvisual children, stable command slots, availability + reasons, resource bar, mock/production test actions through same Command layer. Responsive UI; no write into ECS. Gate unavailable button no shifts, removed ID invalid, multi grouping, command rejection visible.
- 03.3 Export/pack Windows x64, GPU/FPS informal plus telemetry at 1k/10k/50k draw stress if meaningful; test frame ownership, interpolation/teleport, pixel/zoom bounds, aggregate no gameplay change. GUI playtest on user's actual hardware. No claim 50k complete game.

## Phase 04 – First Playable (v0.4.x)
| Teil | Minimal Vertical Slice / Tests |
|---|---|
| 04.1 | Flat maps (small e.g. 64²/128² candidates), Fixed Route and Mazing, goals/spawns, movement/BFS + foot placement, transactional build no full block incl active segments, cost-free test -> cost-bearing in 04.3. Brute-force oracle; map validation; no 4096² real-time guarantee. |
| 04.2 | waves/goal leaks, HQ/player/team outcome, pause, basic enemies and damage. Start simple wave complete, then timed/prepare/ready; tests overlapping waves and last wave, no leak kill reward. |
| 04.3 | resource accounts (Gold/Energy), generation/capacity/flow, instant/preproduce, single job+queue+inventory, purchase/place/sale; phase/area constraints. Q12–16 before final mechanics. Tests no partial costs, whole footprint, capacity/cooldown/order/refund. |
| 04.4 | tower & Child weapon, different attacks incl projectile obstruction/priority switching, resist/shield, slow aura/buff, kill reward policies; 3 tower/enemy candidates; no friendly fire even with walls. Hit once; tie ID; support stats/provenance fixture. Q17–18. |
| 04.5 | full session loop with two small scenarios (mazing/fixed), one simple faction, fixed wave count, shared/single goal, UI build/upgrade/target priority, inspector/statistics, Save/Replay/rules patches, packaged Windows. End-to-end test from new match → win/lose → save/reload/replay same hash; user reviews UX/loop. |

Work toward playable feature early; order among 04.2/04.3/04.4 may vary if dependencies documented. First Playable criteria: existing tower defense loop is actually fun/testable, not every future feature. Team Split/Last Hit and two maps as agreed, multiple wave-start modes progressively; no final balance. Unresolved economics/gameplay choices with user prior to consequential implementation, not chosen unilaterally now.

## Phases 05+
| Phase | Goal / release gate |
|---|---|
| 05 | Session over LAN then Internet-ready transport; 8 human target, shared controls, saved game lobby + pause; pipelined batch/RTT tests, deterministic progression and mismatch detection; dedicated Host candidate. Internet only after authentication/encryption/rate-limit/NAT plan; live Join later. |
| 06 | contrasting second faction and hybrid acquisition, different resources/tech/scopes, transfer, mobile auto-target defenders, Tower War, Auto-Cast/Stats; prove engine extension via Rules/components/handlers not forked engine. |
| 07 | trusted registered Code Mods + data mods, full dependency/identity checks, compatibility/Rules/map editor, scenario profiles, trade offers; reject untrusted code automatically loading (never execute without consent), extensibility tests, no arbitrary cross-version promise. |
| 08 | integrated scale test 4096²/10k/8 and bottleneck work; advanced automation/blueprints, GPU fluid effects/3D optional. Navigation and combat scale gates evaluated earlier, not postpone correctness until 08. |
| 09 | optional Steam adapter, Workshop/relay/achievements etc per user, rights/notices/security/publishing; offline build remains independently playable. |

Project may reorder substeps after user feedback; not freeze content or target date. Requirements traceability and limitations updated at every tranche. Next deliverable 01.1 **Simulation Foundation – numerische und organisatorische Basis**, with precise commands and expected outputs, before ECS/world composition.

**Stand v0.1.0:** F01–F06 implementiert und auf Linux geprüft ([Bericht](../development/implementation/PHASE_011_FOUNDATION.md)); Windows-Praxistest/PowerShell und optionales MTP-IPC offen. Nächste 01.2/F07–F11. Keine anderen Gates vorzeitig bestanden.

**Stand v0.1.1:** v0.1.0 Windows-CLI-Smoke vom Nutzer bestätigt. F07–F11 implementiert und auf Linux in Debug/Release geprüft ([Bericht](../development/implementation/PHASE_012_ECS.md)); separate v0.1.1 Windows-Abnahme offen. Nächste 01.3/F12–F16; F17–F20 danach.

**Stand v0.1.2:** v0.1.1 Windows-CLI-Wertausgabe vom Nutzer exakt bestätigt. F12–F16 implementiert und auf Linux in Debug/Release geprüft ([Bericht 01.3](../development/implementation/PHASE_013_SIMULATION.md)); v0.1.2 Windows offen. Nächste 01.4/F17–F20; volle Cross-Process-Hashkette und Lastmessung nicht vorgezogen.

**Stand v0.1.3:** v0.1.2 CLI-Ausgaben inkl. Hashes unter Windows durch Nutzer vollständig bestätigt. F17–F20 Linux-/lokale Gates geprüft; F18/F20 Nutzer-Windows-Praxistest des neuen Pakets angefragt, keine Garantie für weitere Plattformen. [01.4](../development/implementation/PHASE_014_VALIDATION.md). Nächster Schritt 02.1 nach Nutzerfreigabe. Kein neues Gameplay/Rules/Persistence in 01.4.

**Stand v0.2.0:** F18/F20 Nutzer-Windows-Abnahme v0.1.3 bestätigt; 02.1 lokale R01–R06 mit produktivem Rules-Loader, ECS-Bootstrap und StateHash v2. [02.1](../development/implementation/PHASE_021_RULES.md). 02.2 erst nach Nutzerabnahme. Keine Persistenz, Session oder Mod-Aktivierung vorgezogen.

**Stand v0.2.1:** Nutzer v0.2.0 Windows-Abnahme/Rules-Experimente bestätigt. 02.2 produktive LocalSession, Commands/Permissions/Wallet, v3 StateHash, direkte kanonische Batch-Wiederausführung, [C01–C07](../development/implementation/PHASE_022_SESSION.md). Nächster Schritt 02.3 nach Nutzerabnahme; 02.4 Replay separat.

**Stand v0.2.2:** Nutzer v0.2.1 bestätigt, [S01–S07](../development/implementation/PHASE_023_SNAPSHOT.md) lokal nachgewiesen; 02.4 Replay nächste Iteration nach Nutzerabnahme.

**Stand v0.2.3:** Nutzer v0.2.2 bestätigt; [P01–P07](../development/implementation/PHASE_024_REPLAY.md) lokal nachgewiesen. Phase 02 lokal abgeschlossen; nächste 03.1 produktiver Client nach Nutzerabnahme. Keine Spielbarkeit vorgezogen.

**Stand v0.3.0:** Nutzer v0.2.3 Windows bestätigt, 03.1 produktiver Godot-Client mit 601 identischen Grenzen plus Callback-Smoke/Single-Pick lokal geprüft; Windows-Visualisierung noch offen. Nächste 03.2. [Bericht](../development/implementation/PHASE_031_CLIENT.md).
