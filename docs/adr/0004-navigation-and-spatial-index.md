# ADR 0004 – Navigation und Spatial Index

Datum: 18.12.2026 · Status: vorgeschlagen; T04 Linux-Probe bestanden, Worst-Case-Rebuild und Combat-Gates offen.

Kontext: REQ-NAV-001–005, REQ-BUILD-001–003, REQ-MAP-001–003, REQ-PERF-001–002.

Vorschlag: unabhängige Mapflags (Walk/Build/Projectile/Belegung/Fixed Route). Ein Navigationsraster mit feiner Fixed-Point-Weltposition und bei Bedarf orthogonalem Startmodell. Reverse BFS (gleiche Kantenkosten), später Dijkstra (variabel), pro Goal/Bewegungsprofil und Navigation-Domain, nicht pro Gegner. Explizit erlaubte Gebiete/physisch getrennte Arenen profitieren von regionalen Feldern; kein Zwang zur aufgeteilten Karte und keine falsche lokale Erreichbarkeit auf offenen Karten. Deterministische Gradienten-Ties. A* für individuelle Ziele; kein Per-Agent-A* für 10k Mobs. Fixed Route als separater Waypoint-Fortschritt mit konservativer Reservierung, genaue Build-/Radiusregeln offen.

Bau: Footprint in hypothetischem State prüfen, alle Spawn-/aktiven Endpunkte/Goals, inklusive noch befahrener Segmente, mit Kandidatenfeld validieren. Erst erfolgreiche Prüfung atomar committen (Gebäude, Map, Ressourcen, Nav-Version). Geordnete Build-Aktionen; alte Felder bleiben live bis Commit. Ablehnung darf nichts kosten. Für große verbundene Karten darf vollständiger Rebuild nicht unbudgetiert im Tick laufen; inkrementelle/hierarchische Ansätze noch zu evaluieren. Feste Work-Units/Tick statt Wandzeit, pending Commands und Version/Revalidation definieren; niemals Threadabschluss als autoritative Tick-Bedingung. T04 selbst ist synchron.

Spatial: uniformes Bucket-Grid (Kandidat 32/64 Nav-Felder, abhängig von Reichweiten/Dichte), deterministisch reindexieren. Single-best mit ID-Tie statt alle Treffer zu sortieren, alle Treffer nur wenn Effekt sie wirklich braucht. Cluster-/Worst-Case-Budgets, Updatefrequenz, räumliche Heterogenität messen; keine Garantien.

Nachweise und Grenzwerte: [T04](../development/evaluation/T04_NAVIGATION.md). Kein Radius/Clearance, diagonales oder geglättetes Pathing, Tunnel-/Swept-Kollision, weighted/hierarchische Suche, inkrementelles Update oder GPU-/Windows-Test. Interaktive Produktionsnavigation erst nach Scopeentscheidung.
