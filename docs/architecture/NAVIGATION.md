# Navigation und räumliche Daten

REQ-NAV-001–005, REQ-MAP-001–003, REQ-BUILD-001–003, REQ-PERF-002. Eine flache, zusammenhängende Karte. Terrain kompakt, z. B. Flags für Bewegungs-/Bau-/Projektilmaske; Räume/Regionsdefinitionen logisch. Placement Grid, Footprint, Navigation Grid getrennt. Weltkoordinaten kontinuierlich im Sinne feiner Fixed-Point-Werte; Navigationsgrid diskret. Größe eines Felds nicht festgelegt. Keine Gegner-Gegner-Kollisionsauflösung.

## T04 Nachweis und Engpässe (v0.0.2)

[ADR 0004](../adr/0004-navigation-and-spatial-index.md), [Messungen](../development/evaluation/T04_NAVIGATION.md): Reverse-BFS und A* gegen Oracle, axis-aligned Fixed Route, segmentweise kontinuierliche Bewegung; Build-Transaction inkl. aktivem Zwischenziel, unabhängig von Owner. 4096² global gültiger Rebuild median ca. 230 ms, 208 MiB Arrays, isolierte 512² Domain ca. 1,64 ms (andere Topologie). Kein freier Chunk-Trick; große verbundene Felder benötigen budgetierte/hierarchische/inkrementelle Rebuilds (nicht implementiert). Uniforme Buckets für Range- und Single-Best-Queries; dicht gedrängte Gegner kosten deutlich mehr. Build-/Fallback-/Multi-Profile-Strategie vor Produktionsnavigation spezifizieren.

## Modi

- Mazing: dynamische Hindernisse, deterministische Pfadfindung. Gegner haben Ziel. Viele gleiche Ziele → Reverse BFS (gleiche Kosten) / Dijkstra (verschiedene Kosten) als Kandidat für Distanz-/Flow Fields. Eindeutige Nachbarn/Distanz-Tie-Breaks. Flow Field teilen pro Ziel/Bewegungsprofil; effiziente Invalidierung nach Änderungen. Pfadglättung nur bei kollisionsfreiem Verlauf (kein Abschneiden von blockierenden Ecken).
- Fixed Route: definierte Waypoints/Segments, freie geometrische Bewegung entlang Route; unabhängig von Mazing, durch Bau nicht blockierbar (z. B. reservierte Zonen). Path progress für First/Last. Verhalten von nicht-blockierenden Gebäuden auf Route und Flugtypen offen.
- Individuelle mobile Ziele: A* als Kandidat, spätere hierarchische Suche/Cache. Kein genereller perfekter RTS-Pathfinder als frühe Voraussetzung.
- Bewegungsprofile können Clearance/Footprint, Größe, Terrainkosten, Flugfähigkeit besitzen; Kollision/Masken getrennt von Rendering.

## Bauvalidierung

Geplanter Footprint zunächst als hypothetische Änderung testen, Erreichbarkeit aller relevanter Spawn/Ziel-Kombinationen und aktiver Gegner sicherstellen. Bei ungültigem Weg atomar ablehnen (keine State-/Kostenänderung); auch beim parallelen Bauen geordnete Prüfung gegen bereits angewendete Commands. Validierung nach MovementProfile; Footprint darf aktive Gegner nicht unzulässig überdecken/einschließen. Juggling ist zunächst erlaubte emergente Strategie, prüfen nach Spieltest. Konfigurierbare Alternative (Angriff auf Blocker) langfristig möglich, nicht Standard.

## Skalierung

4096² Felder → 16,78 Mio. Zellen. Vollständiges Neuberechnen je Bauaktion bei 30 TPS kann teuer sein. Chunks (64² als Beispiel, mehrere Größen messen), compact arrays / bitsets, Region-Portale/hierarchische Pfade oder inkrementelle Berechnung prüfen. Keine globalen unbudgetierten Per-Agent-A*-Queries. Bei asynchronen Berechnungen deterministischen Commit/Version/Timing definieren; niemals Zustand vom Threadabschluss in Wandzeit abhängig machen. Nur LOD des Renderers, Simulation darf entfernte Spieler nicht auslassen. Range/Collision Queries über Spatial Index (z. B. uniformes Grid/Chunks, Alternativen testen), query results stabil ordnen. Projektilobstruktion durch Wände über definierte Kollisionsmasken, Sweeps/Segmentchecks (Tunneling vermeiden). Chunkgrenzen, Worst Case Bau-/Verkaufsserien, Engstellen und mehrere Goals testen.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/03_SUBSYSTEM_CONTRACTS.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.
