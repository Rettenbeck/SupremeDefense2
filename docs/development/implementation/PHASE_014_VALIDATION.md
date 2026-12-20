# Phase 01.4 – Foundation Validation (v0.1.3)

20.12.2026 · Ausgangspunkt getaggtes, sauberes v0.1.2 (Commit 4522a61;
ausgeliefertes Source-ZIP SHA-256 a3832f1d2ca788a6de3bed4bff9c1bce328f0cb4c387a755b75331cfb8c98588).
Der Projektinhaber bestätigt v0.1.2 Windows-CLI-Ausgabe inklusive aller fünf gedruckten Hashes exakt. Nutzer hat 01.4 freigegeben.

**Scope:** F17–F20 der [Spezifikation](../../specification/04_IMPLEMENTATION_PLAN.md).
Echte produktive Simulation, unabhängig von ECS-Insertorder, Prozess, Build,
Seed-Variation, Diagnose und synthetischer Belastung. Keine neue Gameplayfunktion,
kein produktiver Rules-/Save-/Replay-/Session-/Netz-/Mod-/Godot-Code, keine 4096²
Navigationswelt, keine Änderung an Versionspins. F18/F20 manueller Windows-Test
der neuen Version separat nach Lieferung. Keine strenge Timing-Schwelle.

## 1. Fixture und Hashkette

Neue diagnostische CLI in SD2.Headless (kein neuer Produktions-Scheduler).
64/1000/10000 generische bewegte Agents mit Position, Motion (beide Achsen,
wechselnde Vorzeichen, Bruchteile), explizitem Owner und Target. Sieben
zusätzliche Entities: ein Team, zwei Spieler, zwei Türme, eine Child-Waffe
(inherited ownership), ein eigenständiges Geschoss (historische SourceSnapshot,
explizites Ownership, live Target). Agents sind **keine Gegner mit Pathfinding**;
Geschoss und Türme greifen nicht an. Startposition im Bereich einer 4096er Karte,
aber keine Terrain-Daten oder Grenzen geladen. Je 30 Ticks erzeugen derselbe
typed Command-Pfad und das reale System einen Marker + Echo, dann entfernen
Commands beide. Ein fremder und ein konkurrierender Auftrag werden abgelehnt;
RNG wird vom erfolgreichen Deploy verbraucht. Keine unbegrenzte Entity-Zunahme
(IDs monoton, max. +2 gleichzeitig). Jede Step-Receipt, Entity-Anzahl, Pending,
Allocator und jeder Tick werden geprüft, alle bewegten Agents am Ende gegen
unabhängige geschlossene Formel für Position und signed Rest verglichen.

- `--verify`: drei interleaved Worlds (forward, reverse, anderer Seed reverse),
  jeder Hash S0–S600 verglichen, unterschiedlicher Seed verändert tatsächliche
  RNG-abhängige Motion und alle Hashes. Beobachter lesen andere Anzahl Frames;
  kein State-Einfluss. Separate Worlds normal/perturbed starten identisch,
  t31 typed Deploy mit Offset +1 raw (0,000001 Welteinheiten). Nur
  `entities[74].sd2.position.x.raw:101033334->101033335` unterscheidet sich,
  t0–t30 identisch.
- `--chain [--seed <uint64>] [--reverse]`: 601 einzelne Hashes, danach Digest
  SHA256 der Aneinanderreihung aller 32-Byte-Hashwerte (S0 inklusive, keine
  textuelle Zeilenendungsabhängigkeit des Digests). Keine Replay-Datei;
  Fixture baut dieselben typed Inputs lokal. Andere Seeds gültig, nur 42/99
  haben externe Goldens für den kleinen Fall.
- [verify-chains.py](../../../experiments/results/PHASE-014/verify-chains.py):
  unabhängige frische Debug-/Release-CLI-Prozesse für 2 Seeds × 2
  Insertorders × 2 Konfigurationen × 2 Wiederholungen = 16 Prozesse;
  jeder der 9.616 Hashwerte verglichen mit Python-Oracle und Bytegleichheit
  der vollständigen stdout pro Seed. Linux ausgeführt, Python stdlib optional.
- [canonical-oracle.py](../../../experiments/results/PHASE-014/canonical-oracle.py):
  separate Referenz für geschlossene Bewegung, PCG32, geplante typed
  Fixture-Zustände und binären little-endian v1-State-Stream. Kein C#,
  ECS oder produktiver Step im Oracle. Vollständige Rohketten abgelegt.
  01.3 unabhängiger Oracle und bestehende Hashes bleiben unverändert.

### Erwartete Chain-Digests

| Fall | SHA-256 über S0–SN |
|---|---|
| 64, Seed 42, 600 | `149b932646a6ab2319d2d5c89b185668212ac53067380ec03709d194fa2ec5ff` |
| 64, Seed 99, 600 | `0cf3a7fcd27a19bbb566e8d7841d4a8683726c363c5988cde700e84e348c561b` |
| 1000, Seed 42, 390 | `2381306a8dac6743d670851dc9876d658ae1fbe57456a7a4956d34ddbe4f6a0a` |
| 10000, Seed 42, 390 | `6bd4dbe4a34bbd23dae469a60dcd6d2586af0abf8c6b272d4e0087f6b5969590` |

## 2. Belastungstest – Methodik

`--bench [--json] [--reverse]` (Release). Zwei Fälle nacheinander in einem
Prozess, je 90 Warmup + 300 Mess-Ticks (S91–S390). Drei frische Prozesse pro
Hash-Implementierung, Reihenfolge forward/reverse/forward; vor und nach
Optimierung je 900 Mess-Ticks pro Größe. Keine konkurrierenden eigenen
Builds oder Regressionen während dieser Messreihen. Geteilter virtualisierter
Host, kein garantierter CPU-Takt oder exklusiver Host, keine isolierte
CPU-Affinität. Keine Forced-GC oder GC-Tuning. Prozess GC workstation
(ServerGC=False), AMD EPYC 9V74, 9 logische CPUs sichtbar, ca. 9,7 GiB
MemTotal, Debian 13 Linux x64, SDK 10.0.405, .NET 10.0.16.
Beide Messreihen gleicher Code außer Hash-Encoder (Baseline: v0.1.2-Encoder
mit neuer Benchmark-Fixture; Optimierung: v0.1.3-Encoder). In einem
separaten Wegwerf-Clone reproduzierbar, indem nur
`src/SD2.Simulation/Diagnostics/CanonicalState.cs` aus Tag v0.1.2 übernommen
wird. Kein Downgrade der ausgelieferten Source.

Gemessen: Stopwatch elapsed für komplettes `SimulationMatch.Step`
(Validierung, Input, Due Intents, Movement, sortierter detached Frame,
SHA256, Receipts) und managed Allokationen des aufrufenden Threads
(GC.GetAllocatedBytesForCurrentThread). Batches vorher erstellt; Bootstrap,
Warmup, Oracle-Prüfungen, Chain-Akkumulation und Ausgabe nicht in Step-Zeit.
GC-Counts Gen0/1/2 sowie Prozess-CPU- und elapsed-Zeit über ganze Sampleloop
(inkl. Checks/Akkumulation, GC und andere Runtime-Threads); CPU-Zeit ist
aggregiert, nicht identisch mit Tick-Walltime. Process-WorkingSet vor/nach
Messbereich plus PeakWorkingSet des gesamten bis dahin gelaufenen Prozesses
(inkl. vorherigem 1k Case); kein exakter Heap-/retained-state-Verbrauch.
Keine GPU, keine Spielzeitverzögerung; so schnell wie möglich. Per-tick
Timing enthält Scheduler- und GC-Stalls. Nearest-rank p50/p95/p99 über
900 gepoolte Samples, kein Interpolieren. Rohdaten je Prozess und
[summarize-benchmarks.py](../../../experiments/results/PHASE-014/summarize-benchmarks.py).
Chain-Digest inkludiert Warmup und S0; jeder Lauf gilt nur bei Golden-Match
und korrekten Fixture-Endpunkten als erfolgreich.

## 3. Ergebnisse

| Agents | Encoder | p50 ms | p95 ms | p99 ms | max ms | >33,33ms / 900 | MB allokiert/tick (dezimal) |
|---:|---|---:|---:|---:|---:|---:|---:|
| 1.000 | vorher | 1,70 | 4,69 | 10,35 | 82,03 | 3 | 0,715 |
| 1.000 | streaming | 0,95 | 4,86 | 10,05 | 37,50 | 1 | 0,207 |
| 10.000 | vorher | 8,54 | 17,60 | 28,46 | 47,81 | 4 | 6,083 |
| 10.000 | streaming | 5,78 | 11,53 | 15,10 | 20,82 | 0 | 1,901 |

| Agents | Encoder | Gen0/1/2 (summiert über 3 × 300) | WS nach Lauf (MiB Min–Max) | CPU-Zeit je Sampleloop (ms Min–Max) |
|---:|---|---|---|---|
| 1.000 | vorher | 150/150/150 | 58,4–63,4 | 834–1.372 |
| 1.000 | streaming | 42/42/42 | 59,0–62,5 | 697–912 |
| 10.000 | vorher | 782/724/724 | 81,9–108,6 | 3.165–4.366 |
| 10.000 | streaming | 267/235/235 | 75,5–76,7 | 2.222–2.492 |

Peak WorkingSet 10k Max über Prozesse 113,5 → 112,7 MiB (kumulativ),
kein gleich großer Rückgang wie bei Allokationen. 10k Einzelprozess-p95
vorher 15,89–20,45, nachher 9,79–12,80 ms. 1k p95 vorher 3,42–5,31,
nachher 2,41–7,21 ms; Streuung, keine Behauptung p95-Verbesserung am 1k Fall.
10k Allokationen ca. 68,7 % geringer, gepoolte p95 ca. 34,5 % geringer.
Full Step noch etwa 1,90 MB/Tick ≈57 MB/s bei 30 TPS hypothetisch,
verbleibender GC-Druck und Full-frame-Sort/Capture weiter beobachten.
Gen-Counts sind kumulativ je Generation (nicht summieren als disjunkte
GC-Ereignisse); keine Behauptung, alle Ausreißer seien GC-bedingt.

**Entscheidung:** CanonicalState-Walker/type ordering/schema/bit encoding
unverändert, statt wachsendem ArrayBufferWriter inkrementelles SHA256 in
16 KiB Blocks; größerer einzelner Textwert Fallback, gleiche Bytes.
Field Dump schreibt keine Binärdaten mehr. Neue Hash-Operation allokiert
einen kleinen festen Puffer, auch für kleine States, und IncrementalHash;
kein Shared Memory, keine State-abhängige Hashkadenz, keine Pool-Lifetime-
Komplexität. Keine Änderungen an Frame-/Thread-/Restore-Vertrag. Diese
reversible Optimierung ist durch Vorher/Nachher-Messung begründet, nicht
durch angenommene theoretische Kosten; kein weiterer spekulativer Umbau.
64/1000/10000 Hashketten und 01.3 CLI-Ausgaben unverändert.

**Interpretation:** Bei 30 TPS wären 33,33 ms pro Tick verfügbar; p95
11,53 ms in diesem synthetischen Test entspricht ca. 35 % des nominellen
Budgets. Übrige ca. 21,8 ms bei p95 sind keine garantierte Reserve,
da echte weitere Systeme die Lastverteilung und den State verändern.
Kein echter Full Game- oder 10k-Gegner-Test, keine 4096² Nav-Arrays,
keine UI/GPU/Netz/Session/Combat/Economy, kein sustained-hour-Test.
1k-Ausreißer >33 ms trotz kleinerem Fall belegt Host-/Runtime-Variabilität.
Nicht auf Nutzerhardware extrapolieren. Kein absolutes Timing-Pass-Gate.

## 4. Foundation-Review

- F01–F06: numerische Basis, isolierte Assembly, pinned SDK/Packages, checked
  Fixed6/RateAccumulator/PCG32; weiterhin alte Unit- und CLI-Regression.
- F07–F11: Arch intern, stable IDs und Parent/Ownership/Team/Target/Attribution,
  lifecycle/deferred changes; spätere Registry/Mod-Schemas nicht vorwegnehmen.
- F12–F16: privat besessene World, fixed single-writer Tick, typed Batch und
  Receipts, validation, phase barrier/pending, detached immutable Frame,
  canonical v1 eventuelle Unterschiede lokalisierbar; kein generischer
  Rollback oder threadsafe Publishing. Alle alten Gates weiter geprüft.
- F17: 601 boundaries je Seed, interleaved forward/reverse, alternativer Seed,
  Debug/Release, unabhängiger Oracle. Bestanden.
- F18: 16 frische CLI-Prozesse, 9616 Einzelhashes, Dump/Diff Fehler-Injektion,
  Linux bestanden; Windows v0.1.3 Hashkette und Paket-Run angefragt (kein
  pauschaler Cross-Platform-Nachweis).
- F19: 1k/10k echte Step-Last inklusive Hash, 3×300 Samples nach 90 Warmup
  je Version, Rohdaten/GC/CPU/WS, 4 unabhängige Chain-Goldens. Bestanden,
  keine Ziel-Hardware-Leistungszusage.
- F20: 118/118 Unit-Tests Debug und Release, neue 14 Testfälle; alte 104
  weiterhin erfolgreich. Alte `--sim` Seeds 42/99, `--ecs`, `--demo`
  in beiden Builds exakt wie 01.3. Historische Probe-Regression und
  Auslieferung separat unten. Kein Vorziehen von Phase 02.

Damit ist die technische Foundation für den nächsten konkreten
Anwendungsfall bereit. Nächste Phase 02.1 erst nach Nutzerabnahme:
embedded default Rules/Export, strikte JSON-Validierung, geordnete
Mergepatches, stabile ID-/Rules-Registry und Hash. Darauf aufbauend
Session/Commands (02.2), Snapshot (02.3), Replay (02.4). Kein generischer
Code-Mod-Manager, kein fertiges Fraktionsdesign oder Gameplay.

## 5. Reproduktion / Windows-Abnahme

Windows x64 Standalone-ZIP ganz entpacken; Run Demo.cmd (oder
`SD2.Headless.exe --validate`). Erwartet SD2_VERIFY_PASS, SD2_BENCH_PASS,
SD2_PHASE01_PASS und Exit 0; Werte der vier Chain-Digests oben exakt.
Zeit/GC/RAM ausdrücklich hardwareabhängig. Nur Verify: `--verify`.
Raw JSON: `--bench --json` (Shell-Umleitung in eigene Datei möglich);
`--chain --seed 42 --reverse` für 601 einzelne Hashes. Legacy-Demos
unverändert `--sim [--seed 99]`, `--ecs`, `--demo [--seed 99]`.
Mit .NET SDK und beiden gebauten Konfigurationen:
`python experiments/results/PHASE-014/verify-chains.py artifacts/phase014-local`.
Rohprotokolle: [PHASE-014](../../../experiments/results/PHASE-014/).
PowerShell-Wrapper aus 01.1–01.3 und optionaler MTP-Testpfad hier nicht neu
ausgeführt. Native xUnit-Runner geprüft.

## 6. Regressions- und Auslieferungsnachweis

T08 full Release-Suite 42/42 passed, 0 failed, 0 skipped inkl. TCP-Loopback,
Godot Headless T01/T07. Erster Harness-Aufruf hatte irrtümlich Godot-Verzeichnis
statt Executable (38 passed, 2 failed, 2 skipped); vollständig mit korrektem
Pfad wiederholt, beide Logs aufbewahrt. Kein Code-Fix hierfür erforderlich.
T09 5 negative Archivtests, repeatable inputs, Projektlizenz-Copy bestanden.
Audit 33 gelockte NuGet-Pakete, Package-Zeilen byteinhaltlich gleich 01.3,
beide RID Locked Restore/Publish erfolgreich. 119 Requirements-IDs inkl.
Status/Prioritäten und Traceability unverändert, alle relativen Markdown-
Links geprüft. [Evidenz](../../../experiments/results/PHASE-014/).

Self-contained x64 CLI-Zips aus Implementierungscommit
`568c8c1c8b90deadec123a1402f73ea6f742102d`, Manifestprüfungen erfolgreich
220 Windows-/219 Linux-Einträge inkl. Manifest. 14 ECS-Lizenz-/Herkunftstexte
und Projektlizenz byte-identisch; PE32+ bzw. ELF x86-64, CMD startet `--validate`.
Linux nativ aus extrahiertem Paket ohne SDK im PATH: `--validate` all four
chain goldens agree, SD2_PHASE01_PASS und Exit 0; `--verify`, `--chain` Seeds
42/99, `--sim` Seeds 42/99, `--ecs`, `--demo` byte-identisch zu Release;
`--version` 0.1.3. Zusätzlicher nativer 10k-Smoke (nicht Teil kontrollierter
900-Sample-Pool) p95 13,16 ms, max 44,80 ms – einzelner Tick über Budget,
weitere Evidenz gegen pauschale Echtzeitgarantie. Windows-Ausführung vom
Nutzer zu bestätigen. Linux-Paket als Testbeleg, primäre Auslieferung
Windows. [Manifeste, Prüfsummen und Smoke-Evidenz](../../../experiments/results/PHASE-014/headless-package-results.json).

## Nutzer-Windows-Abnahme (20.12.2026)

**Windows-Rückmeldung 20.12.2026:** Nutzer bestätigte v0.1.3 alle gemeldeten Hashes und Exit 0; 601 Hashes, unabhängige Oracles, SD2_PHASE01_PASS. 1k p50/p95/p99 0,836/2,252/2,800 ms, max 22,494 ms; 10k 4,077/5,649/6,023 ms, max 6,272 ms, 1.901.503 Bytes/Tick, Peak Working Set 81,8 MiB. Synthetische Messung auf Nutzer-PC, Hardware nicht spezifiziert. Nutzer gab Phase 02.1 frei. [Originalausgabe](../../../experiments/results/PHASE-014/windows-user-output.txt). F18/F20 praktisch bestätigt, keine vollständige Plattformmatrix.
