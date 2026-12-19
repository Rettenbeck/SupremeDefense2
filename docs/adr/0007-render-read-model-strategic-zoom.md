# ADR 0007 – Read Model, Strategic Zoom und Daten-Batching
- Datum: 19.12.2026
- Status: **vorgeschlagen**, T07 headless/CPU-Probe erfolgreich, GUI/GPU/Windows offen.
- Anforderungen: REQ-GFX-001–003, REQ-UI-001/004, REQ-SIM-005, REQ-PERF-001–002.

## Entscheidungsvorschlag
Simulation unabhängig von Godot: geordnete/publishbare Read Models mit stabilen IDs und vorherigen/aktuellen Positionen; Renderer interpoliert, kennt keinen autoritativen State-Write. Kamera fit-to-map bis Detail, Zoom um Cursor (Rand-Clamp), Auswahl via Entitäts-ID. 2D zuerst; massive homogene Objekte mit MultiMesh/Batch, UI/besondere Objekte als Nodes, Material/visueller Typ/Region als Batchkandidaten. Culling/LOD nur optisch; beim Fernzoom statistische Gruppen statt realer Entitäten. Die Simulation läuft für alles. Partikel/Fluids rein kosmetisch.

## Evidenz und Alternativen
[T07](../development/evaluation/T07_RENDERING.md): synthetische 4096², 1k/10k/50k, 180 Oraclefälle, Hash gleich, Headless-API-Tests. 10k overview Ø 739 statt 10k Renderinstanzen; Nahsicht Ø 325 statt 10k Kandidaten. 50k Full Scan schneller als Chunk-Iteration bei kompletter Karte. Keine echte GPU-/per-Node-Benchmarkvergleichszahl. Node pro Agent, direkter RenderingServer, GPU-Instancing sind Alternativen, reale Messung auf Zielhardware steht aus.

## Konsequenzen
Sichtbarkeit skaliert nicht Gameplay; Read Model muss korrekt veröffentlicht oder ownership-getrennt gepuffert werden. Rendering kann später unabhängig 3D werden. Individuelle/aggregierte Glyphen keine endgültige Art Direction. Threading, Interpolations-/Teleportsemantik, Bounds statt Center, Terrain-Chunks, Batchlayout, GUI/Windows/Export/FPS, Effects und Multi-Selection offen. Keine feste Chunk-/LOD-/Zoom-Grenze als Produktanforderung.

**Update 00.4:** Nutzer GUI v0.0.4 mit 50k synthetischen Entities fast 60 FPS und Start des v0.0.5 Windows-Exports bestätigt. Formales GPU-/integriertes Performancegate bleibt offen.
