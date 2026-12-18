# T03 – Determinismus, Mathematik und Replay

**Phase 00.3.2 / v0.0.2 · 18.12.2026 · technischer Spike, keine produktive Simulation.** REQ-SIM-001–006, REQ-CMD-001–004, REQ-SAVE-001/002/004, REQ-TEST-002. T01/T02 wurden vom Projektinhaber bestätigt.

## Entscheidungskriterien

Gleicher autoritativer Zustand unabhängig von Archiv-/ECS-Reihenfolge, Command-Transportreihenfolge und Restore; kontrollierbarer RNG; exakte Ressourcenflüsse; transparente Desync-Diagnose. Kein Renderer, Netzwerk, Modsystem oder vollständiges Kampfsystem nötig für diesen Nachweis.

## Zahlen und RNG

- Alternatives: IEEE-Floats (schnell, aber plattform-/Operationsreihenfolge/FMA-Rundungsrisiken), Dezimaltyp (größer, Kosten/Format), Q32.32 (binäre Skalierung; ca. ±2,147 Mrd. ganze Einheiten), dezimal skalierte int64-Werte. Die Wahl ist nicht durch einen vergleichenden Mathematik-Microbenchmark abgesichert. Für SD2 Kandidat **int64 × 10⁶**, lesbar aus dezimalen Rules, 1 µ-Einheit Auflösung. Der maximal repräsentierbare positive Rohwert ist 2⁶³−1, entsprechend ca. 9,22 × 10¹² ganzen Einheiten. Simulations-Wertebereiche enger validieren; keine pauschale Sicherheit für das ganze long-Intervall.
- Bei 4096 Feldern und angenommener Welteinheit/Feld beträgt das Quadrat der Diagonalen in Rohwerten 33.554.432.000.000.000.000 (größer als Int64). Mit Int128-Zwischenwerten getestet; für extreme long-Endpunkte kann auch Int128 überlaufen, deshalb geprüfte arithmetische Operationen plus Rules-/Koordinatenlimits. Überlauf und Division durch null führen im Spike zu Ausnahme, kein Wrap/Saturate. Im Spiel vor Eingabe/Effect-Commit verhindern, ungeplanten Simfehler reproduzierbar melden. Runden zur Null; Division/Multiplikation können Präzision reduzieren. Rechenrest für Rate/Tick mit Vorzeichen speichern, damit bei konstanter Rate 30 Ticks exakt dem Sekundenwert entsprechen.
- PCG XSH-RR 64/32 (Pcg32), fester Algorithmus, uint64 State + ungerades Increment, deterministische Stream-ID und bounded rejection sampling (kein einfacher modulo-bias). 6 offizielle Referenzwerte für seed 42, stream 54; Wiederherstellung und Stream-Isolation getestet. Nicht kryptografisch, keine Secure-RNG-Verwendung. In Produktion stabile Stream-Namespace/Allocationsregeln, ggf. Substreams nach System/Entity, keine dynamisch zufällig zugewiesenen IDs.
- 30 TPS nur Startwert, nicht fest zugesichert. Fixed-Tick ist bindend; Spielzeit in Ticks/Rechenresten, Renderer interpoliert. Kein Wandzeitwert im autoritativen State.

## Aufbau des Prototyps

[Quellcode](../../../experiments/T03.Determinism/) verwendet Arch, separate AgentId/Motion/Vital Komponenten, stabile ulong-Spiel-ID/monotoner Allocator, acht Goldkonten, zwei RNG-Streams. Commands haben Tick/hostseitige Sequenz/Player; falscher Tick, Duplikat, ungültiger Player oder negative Sequenz → Batch vor Mutation ablehnen; illegale Aktion einzeln ablehnen. Geordnete Verarbeitung (Commands → unabhängige Bewegung → ID-sortierte Schadens-/Reward-/Despawn-Events → Tick erhöhen). Nicht als finale Kampf-/Command-Reihenfolge verstehen. Simulative Test-Agenten erhalten künstlichen Zufallsschaden, bekommen keine echte Tower-AI. Die 646 Abweisungen sind erwartbar (nicht besessene oder nicht mehr vorhandene Agenten, zu wenig Gold).
- Hash v1 mit expliziter little-endian Binärfeldkodierung, Längen, UTF8, SHA-256, Agents nach stabiler ID; Rules/Engine/Format/Mods/Seed/Tick/Allocator/Spawn+Combat-RNG/Konten/Motion+Remainder/Vital. Kein Hash über Memory-Layout, JSON-Whitespace, Telemetrie. Hashberechnung bewusst nicht als Teil des Step-Benchmarks; Snapshot sortiert, zusätzlich Hash sortiert, MemoryStream allokiert. Produktive Kodierung/Streaming/Chunk-Hashes separat messen.
- Save/Replay JSON mit versionsmarkierter DTO, einfache Rules eingebettet, Modliste bewusst leer, Snapshot-Tick-Grenze; nachfolgende Batches extern. 64-bit JSON-Zahlen von JavaScript-Zahlparsern ggf. nicht verlustfrei: Stringkodierung für relevante 64-bit Felder bei T05 entscheiden. Im C#-Probe-Roundtrip exakt; kein generischer/modbarer Codec oder untrusted-Dateivalidator.
- Replay kann bei beliebigem bekannten Snapshot starten, enthält erwartete Hashes. Ein berechneter Hash ist kein Sicherheitsnachweis für Inhalte/Mods.

## Evidenz

[Log](../../../experiments/results/T03-run.txt), [separater Prozess](../../../experiments/results/T03-replay-process.txt), [erzeugte Testdateien](../../../experiments/fixtures/T03/). Linux x64, .NET 10.0.16, SDK 10.0.405, Release.
- 600 Ticks, initial 2048 Agenten, 8 Konten, 1128 Commands; 178 Agenten am Ende. Instanz A normal, B rückwärts erzeugt + Commands umgekehrt geliefert. Gleichheit jedes Tickhashes. Malformed-Batch-Duplikat ohne Stateänderung geprüft; weitere Fehlerfälle später testen. Separate knappe Gold-/Ownership-Competition mit einem akzeptierten von zwei Spawn-Commands und fremdem Boost abgelehnt.
- Snapshot bei 217, 383 weitere Ticks nach Restore; Replay vom Start und ab Snapshot, frischer OS-Prozess liest echtes Replay. Endhash aller ED7C6E6E3BDD2DFFE61466876B51AC22C7C8333527EBF5C8C347AF46A71426CD.
- Manipulierter HP-Wert erkannt + erster Unterschied Entity[2097].Vital.Hp. Mutierter Allocator/RNG verändert Hash. Kein vollständiger Diff für Mods oder beliebige Subsysteme.
- 10k-Arch-Step isolierte Messung 60 Warmup + 300 Samples, 8681 verbleibende Agenten wegen Testschaden; keine Spawns, Hashing/Rendering/Navigation ausgeschlossen. Median 0,1887 ms, p95 0,3108 ms, 314 managed B/Tick (ein Lauf, auf dieser Maschine).
- Getestet auf diesem Linux, kein plattformübergreifender Windows-Nachweis, keine unabhängigen CPU-/Runtime-Versionen, Threading oder Netzwerktests. T03/T04 noch nicht als integrierter Step verbunden.

## Empfehlung

ADR 0003 als Vorschlag: Fixed Tick mit langfristig konfigurierter Rate, eng geprüfte dezimal skalierte int64-Zahlen / Int128, explizite Rundung und Rechenreste, PCG32 Streams, Hostsequenz/ordnungsabhängige Commits und kanonisches versioniertes Hashing. Vor Produktion Regeln für numerische Grenzen, Dezimal-Parsing, Replay-/Hashschema, Error Handling, RNG-Stream IDs und PowerShell/Windows-Multiinstanz verifizieren. Godot floats nur visuell. Keine universelle Determinismusgarantie für Mods.

## Quellen

- PCG, Minimal C implementation und Referenzvektor: https://www.pcg-random.org/using-pcg-c-basic.html (18.12.2026).
- .NET Int128: https://learn.microsoft.com/en-us/dotnet/api/system.int128 (Int128 auch durch SDK kompiliert/ausgeführt).
