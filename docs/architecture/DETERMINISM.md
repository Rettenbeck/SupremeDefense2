# Deterministische Simulation

REQ-SIM-001–006, REQ-TEST-002. Invariante: gleiche Simulationsversion, effective Rules, relevante Mods (inkl. Reihenfolge/Version), initialer State/Seed und geordnete Commands → identischer autoritativer State auf demselben Tick. Nicht behauptet für beliebige Versionen, Plattformen oder untrusted Mods.

## Tick und Zahlen

Vorgeschlagen 30 TPS, jedes Step(Tick, Batch) hat feste simulierte Dauer. Rendering beliebige FPS mit Interpolation aus zwei Zuständen; Pause/Speed durch Zahl der Ticks pro realer Zeit. Kein variabler float deltaTime aus Godot. System-Order explizit, u.a. Eingangsvalidierung/Commands, Spawn/Navigation/Bewegung, Target/Combat, Effects/Produktion/Wirtschaft/Statistiken/Endbedingungen. Diese Reihenfolge nicht final; präzise Tick-Semantik bei Implementation definieren (z. B. gleichzeitige Treffer, Commands vor Wave-Transitions).

T03-Vorschlag (v0.0.2): int64 Fixed-Point mit 10⁶ Rohwerten pro Einheit, Int128-Zwischenwerte, geprüfte Grenzen, Rundung zur Null und Rechenreste. PCG XSH-RR 64/32 getesteter RNG. [ADR 0003](../adr/0003-deterministic-simulation.md), [Messungen](../development/evaluation/T03_DETERMINISM.md). Skalierung nicht final. Zentrale numerische Typen inkl. Division, Rundung, Sättigung/Overflow-Verhalten, Distanzvergleich ohne unnötige Wurzeln, lineare Bewegung, Rechenreste bei Fluss/Zeiten. Bereichsgrenzen und sichere Zwischenwerte mit Worst-Case-Koordinaten/Raten prüfen. Floats im Renderer erlaubt. Eigener oder bestehender deterministischer RNG mit festem Algorithmus/Version, serialisierbarem Zustand und getrennten Streams (z. B. Spawns/Combat; keine globale UI-RNG-Kopplung).

## Kontrollierte Ordnung

Stabile Entity IDs, sortierte oder anderweitig definierte Query-Resultate für ordnungsabhängige Mutationen, eindeutige Tie-Breaks bei Targeting/Pathing/Events/Produktion. Nicht auf Hash-, Dictionary- oder Thread-Ausführungsreihenfolge vertrauen. Deferred Mutations/Command Buffers mit kanonischer Commit-Reihenfolge prüfen. Parallelisierung erst nach Profiling, reine Abfragen parallel und Side Effects deterministisch zusammenführen. Keine Wandzeit, System.Random ohne spezifizierten Algorithmus, unkontrollierten Tasks oder GPU-Simulation im Gameplay.

## State Hash und Diagnose

Kanonischer Hash über alle für künftige Simulation relevanten Felder (Tick, Rules-/Mod-Identität, EntityAllocator, Komponenten nach ID/Type, RNG, pending Jobs/Commands/Events/Timers und ggf. Automatisierungszustand). Kein Hash über rohe Speicherbytes/Padding, Renderzustand, lokale Selection, Netzwerktransport oder rein analytische Logs; Hash-Format versionieren. Ableitbare Caches entweder korrekt rebuilden oder persistieren, sofern sie zukünftiges Verhalten beeinflussen. Bei Hashdifferenz gleichen Tick vergleichen, systematisch Entity/Komponente/Feld/Subsystem lokalisieren. Snapshot/Command Log als Fehlerfixture exportieren.

## Tests

T03 prüfte 600 Tickhashes zwischen zwei Instanzen, Snapshot 217 und Replay in separatem Prozess, absichtliche Feldänderung lokalisiert. Nicht mit vollständiger Spiel-, Mod- oder plattformübergreifender Simulation gleichsetzen.


Zwei unabhängige Instanzen mit gleichem Seed/Batch über viele Ticks vergleichen. Variationen: Entity-Erzeugungs-/Serialisierungsreihenfolge, Save/Load in Tick N, Replay, unterschiedliche FPS/Threading, Paketverzug (gleiche Batches), RNG-Isolation, Build/Navigation. In Windows x64 nachweisen; Plattformübergreifende Garantie nicht voraussetzen. Mod-Determinismus separat prüfen.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/02_SIMULATION_CONTRACT.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

**01.3 produktiv:** SimulationMatch.Step kontrolliert Tick-/Batchshape und Phase; PCG32 Plan-Kopie erst bei Erfolg commit, MotionState signed remainders, System-Echo-Intent t+1, CanonicalState v1 + immutable boundary Frame. Independent Python oracle und 600 Ticklauf geprüft. Vollständige Hashkette/Stress erst 01.4, Rule/Mod Identity/Save-Format erst 02. [Nachweis 01.3](../development/implementation/PHASE_013_SIMULATION.md).

**01.4:** v0.1.2 Windows-Ausgaben identisch (Nutzer). 16 Debug-/Release-CLI-Prozesse mit 601 Zustands-Hashes je Seed/Order/Wiederholung; 1k/10k-Lastketten mit einem unabhängigen Oracle abgesichert. Desync-Injektion bei Tick 31 zeigt nur ein Feld. Streaming SHA-256 behält v1 Vertrag unverändert; keine pauschale Plattform-/Versionsgarantie. [Nachweis 01.4](../development/implementation/PHASE_014_VALIDATION.md).

**02.1:** Für Rules-Matches neuer versionierter Hash-Header (schema 2, sd2.rules.tick.v2, RulesHash) und DefinitionId je definierter Entity. Kein Wechsel für legacy 01.x; kein Mod-Hash oder Persistenzvertrag. [Nachweis](../development/implementation/PHASE_021_RULES.md).

**02.2:** Command-Match v3 bindet Rules und ECS-Wallet je Player, Sessionzustand (Pause/Bindings/ClientSeq/ungefrorene Requests) bleibt außen. Batch-Wiederausführung 601 Grenzen, v1/v2 unverändert. [02.2](../development/implementation/PHASE_022_SESSION.md).

**02.3:** Checkpoint-Restore erhält Hash v1/v2/v3, 601 v3 Fixture-Grenzen (Save 217) plus 384 legacy Fortsetzungsgrenzen inkl. RNG und Pending-Echo. Kein neues Hashschema. [Nachweise](../development/implementation/PHASE_023_SNAPSHOT.md).

**02.4:** Replay v1 bindet Start-Snapshot und Hash jeder committed Grenze, prüft Start und nachfolgende Hashes in frischer World. 601 Full, 384 Save-Start, vier frische Prozesse independent Oracle. Alter v1/v2/v3 StateHash unverändert. [Nachweise](../development/implementation/PHASE_024_REPLAY.md).
