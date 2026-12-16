# Risiken

Konzeptionelle Einschätzung, ohne Messwerte. Risiko = technische/Design-Unsicherheit, kein Nachweis bestehender Defekte.

| Risiko | Einschätzung | Minderung / Nachweis |
|---|---|---|
| Determinismus (Zahlen, Order, Mods, Parallelität) | sehr hoch | früh Fixed-Point/RNG/Hash-Spikes, Replay/Save-Load Differentialtests |
| Dynamische Navigation bei 4096² | sehr hoch | Shared Flow Fields, Chunks/Profiles, realistische Bau-Szenarien, korrekte Erreichbarkeitsprüfung |
| ECS und dynamische Mod-Typen | hoch | gezielte T02/T05 Evaluierung, Lifecycle/ID/Serialization-Tests statt Library-Versprechen |
| Multiplayer Lockstep/Desync, hoher RTT, Hostverlust | hoch | geordnete Batches, Hash/Diagnose, Snapshot/Session-Schicht, Netzwerktests |
| Combat/Spatial/Events bei tausenden Gegnern | hoch | echte Last, spatial index, budgets und Profiling, keine all-pairs queries |
| Save/Replay-Versionen und Mod-Abhängigkeiten | hoch | Format-/Engine-Version, Hashes/Manifest, eindeutige Ablehnung, Migration erst gezielt |
| Beliebiger Code aus Mods | hoch | kein automatisches Ausführen, explizite Vertrauensentscheidung, sichere Dateneingabe; keine Sandbox-Garantie für DLL |
| Scope Creep/vorzeitige Generalisierung | hoch | First Playable, wenige Systeme pro Phase, Mechanismen an konkreten Features beweisen |
| Inkompatible/unbalancierte Inhalte | mittel-hoch | Tags/Requirements/Profile, kuratierte Szenarien, warnings versus hard errors, Balance-Tests |
| Automatisierungsschleifen und übermäßige CPU-Last | mittel-hoch | bounded deterministic VM/queries/commands, Debugger, keine direkten State-Writes |
| Unfaire Ressourcenverteilung, Juggling und Snowballing | mittel | Last Hit vs. Team Split, Verkauf/testbasierte Regeln, Statistik und Balancing |
| Godot/.NET-Integration, Windows-Build, große Zoomstufen | mittel | Versionen verifizieren, unabhängiger Core, frühe Smoke/Export Tests, Batch/LOD |
| GPU-Fluid-Dynamics/3D | mittel-hoch (spät) | visuell-only, experimentell, Qualität/Fallback, nicht kritischer Pfad |
| Kontext-/Projektdrift zwischen Iterationen | hoch ohne Gegenmaßnahme | Versionsrepo, Status/IDs/ADRs, docs in jedem Release aktualisieren |
| Lizenz/Distribution | offen | Lizenzentscheidung/Dependencies/Assets vor öffentlicher Freigabe prüfen |

Siehe [Performance](development/PERFORMANCE_TARGETS.md), [Evaluation](development/TECHNICAL_EVALUATION.md), [Offene Fragen](OPEN_QUESTIONS.md).
