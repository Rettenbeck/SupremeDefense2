# Darstellung, Strategic Zoom, Effekte

REQ-GFX-001–003, REQ-UI-001. Einfache 2D-Orthografik/Bitmap- oder primitive Platzhalter und Animationen zuerst; keine fremden Spielgrafiken übernehmen. Godot .NET als Frontendkandidat. 3D später möglich ohne vollständige 3D-Gameplay-Physik; flache Karte, keine Krater selbst rein grafisch. SimState liefert Read Models/Events, Render-Ticks interpolieren Positionen; Grafik kennt keine autoritativen Kosten, Kollisionen oder RNG.

Strategic Zoom: von einzelnen Waffen, Gegnern und Projektilen bis zur gesamten endlichen Karte (nicht mathematisch unendlich), möglichst Zoom um Cursor, Pan und Selection konsistent. Unterschiedliche Zoomstufen mit LOD: Details nah, Reichweiten/Wege mittig, vereinfachte Symbole oder aggregierte Gegnergruppen fern. Culling/Chunk-Batching/Instancing, nicht zwingend einzelne Godot Node für jede Entity; Render-/UI-Performance messen. Gegnerüberlappung optional rein visuelle Abweichung klein halten, Trefferposition nicht irreführend. Simulation aller Bereiche vollständig, unabhängig von Sichtbarkeit.

## Explosionen (experimentell langfristig)

Aus Simulationsereignissen Damage/Explosion erzeugt Client kosmetischen Effekt. Spielmechanisch Schaden/Radien im deterministischen Core; keine GPU-Fluid-Rückkopplung. Stufen: animierte Sprites → GPU-Partikel, Feuer/Rauch/Trümmer → Noise/Turbulenz/Shader und Shockwave → lokale 2D-GPU-Fluid-Felder (Velocity, Temperatur, Dichte) → optional 3D/volumetrische Effekte, teuer. Überlappende lokale Explosionen könnten sich visuell beeinflussen. Qualitätsstufen, Effektbudget und Fallback bei vielen Explosionen/GPU-Limits. Experimente erst nach First Playable; keine Echtzeit-Fluids- oder 3D-Performancegarantie. Separate Grafik-RNG erlaubt unterschiedliche kosmetische Darstellung ohne Desync.

## T07-Evidenz (v0.0.4)

[Rendering Lab](../../experiments/T07.Rendering/README.md) und [T07-Bericht](../development/evaluation/T07_RENDERING.md): unabhängiges synthetisches Demo-Model, synchroner previous/current Read Model, Camera-Fit/Mausanker/Pan, exakter interpolierter Center-Culling-Test mit 128er Chunkindex, 3 LODs, stabile ID-Pick, dynamischer MultiMesh Buffer, 1k/10k/50k im Linux-Headless. CPU-Oracle und Statehash bestanden; damals GPU/GUI/Windows, echte Terrain-/Combatintegration, Auswahlgruppen, Bounds-/LOD-Hysterese/Threading offen. ADR 0007 Vorschlag, nicht finale API.

## Nutzer-Praxistest und Distribution (v0.0.5)

Nutzer meldete erfolgreichen Start von v0.0.4: Zoom und visuelle Gruppen intuitiv, größtes Szenario mit 50k synthetischen Agenten fast durchgehend 60 FPS. Keine formale Messung; Hardware, Auflösung, VSync und Laufzeit unbekannt. Das ist keine neue Gegner-Zielvorgabe oder Nachweis der realen Spiellast. T09 liefert eigenständig startbares Win64-Testpaket; dessen Windows-Run wurde in 00.4 bestätigt.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/03_SUBSYSTEM_CONTRACTS.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

Nutzer bestätigte auch den Windows-Start der v0.0.5 Release-Dateien. Die Aussage gilt für genau diesen technischen Export, nicht für künftige Spielversionen.

## Produktionsanbindung 03.1

[SD2.Presentation und SD2.Client](../development/implementation/PHASE_031_CLIENT.md) konsumieren echte immutable Frames der Session, ohne ECS-Zugriff. Fixed physics callback 30 TPS, separate Process-Darstellung, Adjacent-ID-Interpolation, New/Gap snap; RenderPlanner Center-Culling, LOD 128er Gruppen bewegter Generic-Entities, echte Tower-ID immer separat, zwei MultiMesh-Puffer. Zoom/Pan/pick sind kosmetisch. Kein T07-Verweis im Produktivgraph. 4096² rein visuelle Testfläche; echte Karte/Bounds/Teleport/Threading/Stress später.
