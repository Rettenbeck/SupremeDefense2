# T04 – Navigation, Bauvalidierung, Spatial Index

**Phase 00.3.2 / v0.0.2 · 18.12.2026 · technischer Spike, keine produktive Navigation.** REQ-MAP-001–003, REQ-NAV-001–005, REQ-BUILD-001–003/008/010, REQ-PERF-001–002, REQ-COMBAT-001/002, REQ-BUFF-002.

## Kandidaten / Modell

Discrete Grid für Topologie, kontinuierliche dezimal skalierte int64-Position für Sicht und Bewegung (Kandidat 1 Einheit/Feld in Probe), Placement Grid/Footprint später unabhängig. Flat Map Flags: 1 Byte/Feld (Walk/Build/ProjectileBlock/Occupied/ReservedRoute); kein ECS-Objekt pro Feld. Keine Gegner-Gegner-Kollision. Trenne reine Geometrie, Wegkosten, Begehbarkeit, Bebaubarkeit und Projectile Collision.
- Reverse BFS vom Goal: ungewichtete vier Nachbarn, Distanz-Array (int, -1 unerreichbar), Queue (int, jeder Index maximal einmal). Ein Flow Field als Gradient pro Goal/Profile/Domain; O(V+E), kein per-Agent-A*. Eindeutige N/E/S/W-Ties; Walker folgt Segmenten zwischen Zellmitten mit 10⁶er Positionsauflösung. Distanzgradient statt extra Richtungsbyte.
- Dijkstra falls unterschiedliche Bewegungskosten, ggf. Clearances pro Radius/Profil, diagonal nur mit gültigem Ecken-/Footprinttest. Nicht implementiert. A* mit Manhattan-Heuristik + stabiler Tuple-Priority (F,H,Zellindex), nur individuelle Ziele, z.B. mobile Verteidiger. Kleiner Referenzcode; keine großen Applikations-/Allokationsbenchmarks für A*.
- Fixed Route axis-aligned Beispiel (Waypoint/Segment-Fortschritt und reservierte Zellen, unabhängig von BFS). Nicht diagonal, kein Radius, kein allgemeines Kollisionsmodell.
- Regionbegrenzung nur wenn Rules oder tatsächliche Topologie dies erlaubt. Nicht stillschweigend 512er-Chunks als unüberwindbar definieren! Hierarchie mit Portal-/Kostenmodell auf offenen Karten und inkrementelle Distanzupdates (z.B. lokale dynamische SSSP/dirty worklist) als weitere Kandidaten; **nicht** implementiert.

## Korrektheit

[Quellcode](../../../experiments/T04.Navigation/). Drei unabhängige Release-Prozesse bestanden:
- 768 Distanzen einer 32×24 Karte gegen unabhängige Vorwärts-BFS (andere Nachbarreihenfolge); 88 A*-Fälle mit gleicher kürzester Länge, wiederholbarem Pfad und legalen Segmenten. Zwei Goals, alternative Engstellen, letzte Blockade abgelehnt, aktiver Gegner in einer separat abschneidbaren Tasche erkannt (Spawn bleibt erreichbar).
- Staged Map-Mutation + Scratch Fields, bei Ablehnung Originalbytes und Live-Fields erhalten; gültiger Bau und Verkauf inkl. unveränderter anderer Region. Ablehnung bei Überlappung eines aktiven/noch befahrenen Endpunkts. Vorwärtsbewegung über 140 Viertelzellen-Ticks, keine blockierte Zelle. Fixed Route reserviert, Position auf Segment korrekt. Keine Zahlung/Produktion/Netzwerk in diesem Probe.
- Globales Feld mit 4096² Zellen, 10.000 aktive Endpunkte auf einer Seite der Barriere; gültige Footprints, letzter Engpass abgelehnt, Verkauf stellt Terrainhash und Erreichbarkeitsanzahl wieder her.
- 2 physisch getrennte 512² Regionen auf einer 4096² Karte, insgesamt 10.000 Endpunkte; Vergleich aller 262.144 Felddistanzen in einer Region mit globaler BFS exakt gleich; nur verändertes Goal-Field rebuilden.
- Spatial Index: jede der 1000 Abfragen × 4 Bucketgrößen × 2 Dichten geprüft gegen brute-force Kreisrange und nächstgelegenen Treffer; auch rückwärts eingefügte Points, exakte Distanz-Ties nach ID, Radius null und Kartenrand. Kein Nachweis für Segment-/Swept-Queries/Auren-Kosten/Spielbalancing.

## Messungen

[Logs 1](../../../experiments/results/T04-run-1.txt), [2](../../../experiments/results/T04-run-2.txt), [3](../../../experiments/results/T04-run-3.txt). Linux x64, .NET 10.0.16, SDK 10.0.405, Release; geteilte Maschine. Drei Prozesse, pro Fall drei Bau-/Blockade-/Verkaufsvorgänge, Median je Prozess und daraus Median; Initial Compute enthält frische Arrayallokationen, nur einmal je Prozess. Movement 60 warmup + 300 Ticks. Keine Render-/Kampf-/Netzlast. Gesamt-RAM/GC/RSS nicht gemessen; Arraybytes explizit aus tatsächlichen Längen. Rundungen ms.

| Feldgröße | Core-Arrays MiB | Initialfeld ms | Gültiger Bau ms | Letzten Weg blockieren/ablehnen ms | Verkauf ms |
|---|---:|---:|---:|---:|---:|
| 512² | 3,25 | 7,40 | 2,33 | 1,10 | 1,89 |
| 1024² | 13 | 16,97 | 11,70 | 5,22 | 10,30 |
| 4096² | 208 | 491,55 | 229,68 | 115,66 | 237,66 |

Initialfeld 4096² erreicht 16.773.121 von 16.777.216 Feldern; Core-Arrays 16 MiB Flags, 64 MiB aktuelles Field, 64 MiB Kandidatenfeld, 64 MiB BFS-Queue. Zusätzliche Objekte/Prozessspeicher nicht enthalten. Validierungen inklusive 10k aktueller Endpunkte, Blocking-Case schneller, da nur eine Komponente erreichbar. Ein Tick bei 30 TPS = 33,33 ms; volle synchrone Updates verfehlen Budget erheblich. Die normale Walker-Bewegung auf 4096² dagegen Median 0,0172 ms / p95 0,2135 ms für 10.000 (kleiner Hot Loop mit 0,2 Feld/Tick, nur bei Segmentwechsel Field-Lookup, keine ECS/Entities/Weapon Queries, nicht vergleichbar mit vollständiger Spielsimulation).

2 isolierte regionale 512² Felder: 21 MiB Core-Arrays inkl. gesamter 16 MiB Map, zwei aktuelle + zwei Scratch-Felder + 1 Queue. Median gültiger Bau 1,6354 ms, Blockade 0,7782 ms (9 Versuche/Prozess). Globaler Vergleich auf isolierter Karte erreicht nur Region, trotzdem volle Distanzinitialisierung/globaler Queue-Speicher; Initial rebuild inkl. Queue-Allokation 11,0565 ms. **Nicht** gleicher Topologie-/Map-Workload wie obige offene große Karte, keine allgemeine 140× Beschleunigung für Chunks. Beispiel belegt Möglichkeit explizit lokal begrenzter Navigation.

## Spatial Index: Range vs. Single Best

10k Point Agents, 1000 Query-Kreise Radius 64 (plus Rand- und Radius-0-Fälle), gleichmäßig über 4096² oder in 256² konzentriert. 4 Bucketgrößen, 9 Trials inkl. Sortierung stabiler Trefferliste vs. Nearest mit Tie-Break ohne Liste. Brute-force alle Treffer mit reusable List + Sort, 5 Trials, gleicher Range-Test wie Index. Median der Prozessmediane.

| Bucket | Verteilt: alle ms | Verteilt: nearest ms | Cluster: alle ms | Cluster: nearest ms | Indexarrays KiB |
|---|---:|---:|---:|---:|---:|
| 16 | 1,17 | 1,38 | 73,79 | 19,43 | 295,06 |
| 32 | 0,90 | 1,10 | 67,06 | 19,70 | 103,06 |
| 64 | 0,85 | 1,13 | 73,68 | 26,42 | 55,06 |
| 128 | 1,00 | 1,55 | 76,56 | 28,67 | 43,06 |
| Brute-force alle | 51,59 | nicht gemessen | 71,37 | nicht gemessen | – |

Für Bucket32 14.980 Kandidaten und 7542 echte Treffer (verteilt), 2.722.262 Kandidaten und 1.555.600 Treffer (Cluster) über 1000 Queries. Rebuild nach Warm-up ca. 0,06 ms. Brute-force kann bei Cluster und vollständiger Trefferliste vergleichbar/schneller sein; Index beseitigt echte Ergebnisarbeit nicht. Nearest vermeidet Materialisierung/Sortierung, hat andere Semantik; nicht direkt als vollständige Range-Query-Beschleunigung ausgeben. FindBest per Priority beispielhaft; Reichweite/Feuerrate/Target-Acquisition-Limits und Auren mit wirklich vielen Treffern separat profilieren. Statt alle Waffen jeden Tick neue Ziele suchen zu lassen, deterministische Zielretention, feste cadence und ggf. Staggering; keine falsche Gameplay-Zielentscheidung aufgrund undeterministischer Zeitbudgets. Chunkgröße von Navigation, SpatialBucket und Placement voneinander unabhängig. Hardware-/Map-abhängig; keine beste Bucketgröße global zugesichert.

## Umsetzung und offene Architekturgrenzen

ADR 0004 schlägt shared Flow Fields für Mazing, Separate Fixed Route, A* für Einzelziele und uniformes Spatial Grid vor. Synchronous full BFS als Korrektheitsreferenz/kleine Karten. Große verbundene Karten erfordern weitere Arbeit: Arbeitsbudget in deterministischen Work-Units je Tick (keine ms-Abbruchschwelle), pending Build mit eindeutiger Reihenfolge und Map/Goal-Version, gültige live Navigation während Berechnung, aktuelle Endpunkt-/Footprintprüfung vor Commit, Kosten erst atomar bei Erfolg bzw. definierte Reservierung. Parallelisiert nur deterministisch committen. Auch Verkauf und viele gleichzeitige Commands budgetieren. Hierarchische/inkrementelle Wegeplanung, mehrere Profile, Clearance, Geländegewichte, diagonale/glatte Bewegung, bewegliche Goals, Swept Projectile Collision, variable Placement-Grids und echte Welt-/Rules-Integration ausstehend. Kleine getestete Karten und regionale Domains zuerst, kein garantierter 30-TPS-Betrieb auf großer offener Karte. In T03/T04 keine integrierte Vollsimulation.

## Quellen

- Cornell University, BFS und Dijkstra: https://www.cs.cornell.edu/courses/cs312/2004sp/lectures/lec25.asp (18.12.2026). Gleichgewichtete BFS O(V+E); unterschiedliche Kosten später.
- Messwerte: eigene oben verlinkte Protokolle; keine externen Performance-Versprechen.
