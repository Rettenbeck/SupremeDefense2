# T07 – Rendering und Strategic Zoom

Stand 19.12.2026 · Phase 00.3.4 · Anforderungen REQ-GFX-001–003, REQ-UI-001/004, REQ-SIM-005, REQ-PERF-001–002. **Experiment/ADR-Vorschlag, keine Pipeline des späteren Spiels.**

## Scope und Akzeptanzkriterien
- C#-Core ohne Godot: 4096² Welt, 1k/10k/50k synthetische Agenten, alle Schritte bei unveränderter CPU-Simulation, Render-/Kameraabhängigkeit per Hash ausschließen.
- Vollständige Karte sichtbar, stetiger Zoom bis Einzeldetail, Mausanker (außer notwendigem Clamp), Pan/Resize, ID-Auswahl, Anzeige von Render-/Simulationsdaten.
- Sichtbarkeitskandidaten im 128er-Chunkindex, interpolierte Position als endgültiger Test, ursprüngliche IDs und Count-Erhaltung auch bei LOD; Vergleich mit linearer Oracle.
- Godot .NET-Projekt mit einem MultiMeshInstance2D für Agenten, bulk buffer vs. pro Instanz, sichtbarer Prefix / Kapazität; Szene laden und beide Updatepfade automatisiert aufrufen. GUI/GPU/Windows sofern verfügbar, sonst als offen ausweisen.
- Kein Gameplay, keine ECS-/T03- oder T04-Integration (synthetische Integerbewegung auf 16 Sektoren), keine Partikel, 3D oder Fluid Dynamics. Die Zahl 50k ist zusätzlicher Stressfall, kein Produktlimit oder Leistungsversprechen.

## Implementierung und Alternativen

[RenderModel](../../../experiments/T07.RenderModel/) referenziert kein Godot: integer positions in 1/16 units, 30 Hz, Seed 42, previous/current, stabile IDs; kein echter Pfadfinder. Publisher kopiert einen synchronen Snapshot, Renderer sieht ReadOnlySpan. Vorherige Position ausschließlich für Darstellung, Statehash über aktuelle Simulationsdaten und Tick; alle Agenten laufen immer. Nicht thread-safe; später immutable ownership/double/triple-buffer + Events für echte Sim/Render-Threads. UI darf nie ECS schreiben.

StrategicCamera verwendet eine skalare Transform/Inverse, min Zoom = gesamte Karte mit 48 Welteinheiten Rand, max 6 (Designprobe), Cursoranker und Clamp, Resize erhält Overview. Welt mit 16 Sektoren, vier Bahnen/Sektor, Platzhalter-HQ/-Ziele/-Türme, Grid und prozeduraler Glyphentextur. Alle Assets eigene Codeformen. Auswahl read-only mit stabiler ID und nearest/tie per ID, kein Gameplay. 3 LODs: Tactical ab 0,65, Symbols dazwischen, Aggregate unter 0,24 oder bei ganzer Karte; optional force individual. Aggregat in Chunk of current position, nur tatsächlich sichtbare interpolierte Agenten aufsummiert, Schwerpunkt und Symbolgröße, kein neues Sim-Objekt. Chunkgrenzen können bei Bewegung sichtbar springen; spätere Präsentation mit Hysterese/Wechseln und stabilem Cluster-ID prüfen. Sichtkriterium Mittelpunkt, nicht geometrischer Rand; Pick-Radius 12 Bildschirm-Pixel, kann nahe Gruppenmittelpunkten auch nichts treffen.

[Godot-Lab](../../../experiments/T07.Rendering/README.md): ein MultiMeshInstance2D mit QuadMesh und Textur, RGBA pro Instanz, sichtbare Präfixlänge, dynamische Zweierpotenz-Kapazität bis Agentzahl (Shrink bei <= 1/4) statt immer voller 50k Buffer. Bulk Buffer (12 floats / Instanz, Transform2D row-major + Farbe) vs. einzelne SetInstanceTransform2D/Color Calls; Headless durchlaufen, Copy-/GPU-Kosten nicht gemessen. Custom AABB umfasst Karte plus Rand; tatsächliche Sichtbarkeit durch CPU-Planer. Kein Node pro Agent/Projektil. Statische Kartenformen liegen in einem separaten Node; spätere echte Terrain-Chunks/Atlanten und Shader/Partikel unabhängig. Alternatives Sprite2D-per-Entity wäre simpel und gut für wenige besondere Objekte, aber Massendaten sollten ohne Node-Lifecycle-Overhead darstellbar sein; hier **kein** realer per-Node-GPU-Benchmark. GPU-Culling oder RenderingServer direkt erst bei Bedarf. CPU-Chunkindex neu je Tick, Suche mit maximalem Tickversatz 4 Einheiten gepolstert, exakter interpolierter Center-Test; Full Scan beim erzwungenen Einzelmodus auf Gesamtkarte.

Godot offizielle Quellen (abgerufen 19.12.2026):
- https://docs.godotengine.org/en/stable/classes/class_multimesh.html (Instancing, Sichtbarkeit pro Batch, AABB; mehrere 2D/3D Render-Modi, abhängig vom Treiber).
- https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html (Batching, visible_instance_count).
- https://docs.godotengine.org/en/stable/classes/class_renderingserver.html (MultiMesh 2D buffer 8 transform floats, +4 color; row-major).

## Nachweise

- [Model-Test](../../../experiments/results/T07-model.txt): Kameraecken und Roundtrip, Zoomanker, Clamp, Resize, Min/Max; 180 Culling-Oracle-Vergleiche (6 Kombinationen aus 3 Agentzahlen × verteilt/Cluster, 15 Stichproben × 2 inkl. Chunkkante), exakte IDs/Positionen, Aggregatcount, Pick, stale Snapshot/Index ablehnen, Simulationshash mit/ohne Darstellung gleich nach 45 Ticks. Test deckte anfangs Full-Map-LOD bei 1080p auf; behoben durch zusätzliche Whole-Map-Bedingung.
- [Godot-Headless](../../../experiments/results/T07-godot-headless.txt): 30 Ticks pro Agentzahl, Aggregate bei 1k = 479, 10k = 742, 50k = 766; jeweils Full-Mode alle Agenten, beide MultiMesh-Updatepfade, nah weniger Instanzen, Hash unverändert. Separate Golden-Hashes in T08. Headless bedeutet Dummy-Backend, kein visuelles Bild oder GPU-Nachweis. GUI-Start in dieser Umgebung nicht verfügbar (Xorg dummy kann keine Lockdatei /tmp anlegen, kein Display, kein /dev/dri). Windows-Startanleitung vorhanden, Windows noch ungetestet.
- CPU-Benchmark T08: [JSON](../../../experiments/results/T08-bench-1.json), je drei Prozesse, 90 Warmup + 300 Messungen pro Fall, 18 Fälle je Prozess. Median der drei jeweiligen p50 bzw. p95, Millisekunden. Daten und vollständige Methodik in [T08](T08_TEST_BENCHMARKS.md). Keine Framerate-Aussage.

| 10k Agenten | sichtbare Agenten Ø | geprüfte Kandidaten Ø | Instanzen Ø | Plan p50 ms |
|---|---:|---:|---:|---:|
| Gesamtkarte Scan, einzeln | 10000 | 10000 | 10000 | 0,0508 |
| Gesamtkarte Chunks, einzeln | 10000 | 10000 | 10000 | 0,0504 |
| Gesamtkarte Aggregate | 10000 | 10000 | 738,9 | 0,0453 |
| Nah 2× Scan | 154,4 | 10000 | 154,4 | 0,0169 |
| Nah 2× Chunks | 154,4 | 324,8 | 154,4 | 0,0018 |
| Nah 2× Chunks, alle 10k im Sektor 5 | 2629,7 | 5296,7 | 2629,7 | 0,0248 |

50k: Gesamtkarte Scan 0,1434 ms, Chunks einzeln 0,3563 ms, Aggregate 0,2997 ms (Ø 766,8 Instanzen); Nah-Scan 0,1432 ms, Chunks 0,0161 ms (Ø 824,6 von 50k sichtbar, 1636,1 Kandidaten). Aggregation spart Instanzen, aber ist nicht zwangsläufig billiger in CPU; Gesamtkartenscan bei hoher Dichte günstiger, Near-Culling abhängig von Verteilung. Step + Publish + Index bei 10k ca. 0,058–0,095 ms p50 je Fall, 50k ca. 0,295–0,305 ms; sehr einfache Bewegung, kein Combat, Buff, Wire/State/Pathing. 1k teilweise langsamer als spätere 10k-Fälle wegen Reihenfolge/JIT/Umgebung; kein Skalierungsgesetz. Keine GPU, keine Godot-Interop, kein Zeichnen im CPU-Benchmark, kein FPS-Versprechen.

## Empfehlung
Read Model, weiche Interpolation, stabile IDs, pixel-/zoomabhängige LOD, CPU-Culling + MultiMesh Batch nach visuellem Typ/Region. Adaptive Full Scan bei vollständiger individueller Karte; Aggregate mit kompakter Instanzliste. Rendering nie Teil deterministischen Sim-State. Später Chunk-/GPU-Batchgröße, Buffered Publishing, Culling geometrischer Ränder, Auswahlgruppen und Thread-Ownership im echten Layout spezifizieren. Erster visueller Windows-Run und reale GPU/Frame Capture/VRAM/CPU, Draw Call-/per-Node-/Bulk-Vergleich weiterhin Gate. Keine finalen UI/Assets/Weltmaßstäbe. ADR [0007](../../adr/0007-render-read-model-strategic-zoom.md).
