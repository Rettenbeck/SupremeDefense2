# Risiken

Konzeptionelle Einschätzung, ergänzt durch T03–T09-Messungen. Risiko = technische/Design-Unsicherheit; konkrete gemessene Engpässe separat ausgewiesen.

| Risiko | Einschätzung | Minderung / Nachweis |
|---|---|---|
| Determinismus (Zahlen, Order, Mods, Parallelität) | sehr hoch | T03 und produktive 01.4 volle Hashketten Linux bestanden; Windows v0.1.2 Nutzer-Hashes exakt, v0.1.3 Vollkette/Mods/Parallelität/Vollsimulation offen |
| Dynamische Navigation bei 4096² | sehr hoch | T04: 230 ms globaler Rebuild und ca. 208 MiB Arrays; regionale isolierte Felder günstig. Deterministische Budgetierung/Hierarchie/Profiles weiter evaluieren |
| ECS und dynamische Mod-Typen | hoch | T02/T05 Registrierung/Codec-Roundtrip erprobt; Lifecycle, vollständige Mod-API, Trust/Dependency-Manager weiter offen |
| Multiplayer Lockstep/Desync, hoher RTT, Hostverlust | hoch | T06 8 TCP-Clients auf Loopback, Save-Neulobby/Fault/Hash-Diff bestanden, high Delay Barrier > Tickbudget. Pipeline/Input-Delay, Auth/TLS/LAN-WAN/Host-Abbruch offen |
| Combat/Spatial/Events bei tausenden Gegnern | hoch | T04: Query-Index korrekt, Cluster-Range > 33ms, Nearest ohne Sort günstiger. Echte Kampf-/Aura-/Eventlast, Cadence, Budgets, Profiling |
| Save/Replay-Versionen und Mod-Abhängigkeiten | hoch | Format-/Engine-Version, Hashes/Manifest, eindeutige Ablehnung, Migration erst gezielt |
| Beliebiger Code aus Mods | hoch | kein automatisches Ausführen, explizite Vertrauensentscheidung, sichere Dateneingabe; keine Sandbox-Garantie für DLL |
| Scope Creep/vorzeitige Generalisierung | hoch | First Playable, wenige Systeme pro Phase, Mechanismen an konkreten Features beweisen |
| Inkompatible/unbalancierte Inhalte | mittel-hoch | Tags/Requirements/Profile, kuratierte Szenarien, warnings versus hard errors, Balance-Tests |
| Automatisierungsschleifen und übermäßige CPU-Last | mittel-hoch | bounded deterministic VM/queries/commands, Debugger, keine direkten State-Writes |
| Unfaire Ressourcenverteilung, Juggling und Snowballing | mittel | Last Hit vs. Team Split, Verkauf/testbasierte Regeln, Statistik und Balancing |
| Godot/.NET-Integration, Windows-Build, große Zoomstufen | mittel | Versionen verifizieren, unabhängiger Core, T07 Headless Batch/LOD und CPU-Oracle; Windows GUI v0.0.4 und v0.0.5 Export-Start Nutzer bestätigt, integrierte GPU/Performance offen |
| GPU-Fluid-Dynamics/3D | mittel-hoch (spät) | visuell-only, experimentell, Qualität/Fallback, nicht kritischer Pfad |
| Kontext-/Projektdrift zwischen Iterationen | hoch ohne Gegenmaßnahme | Versionsrepo, Status/IDs/ADRs, docs in jedem Release aktualisieren |
| Lizenz/Distribution | offen | Apache-2.0 für Code bestätigt, Dependencies/Assets/Docs/Distribution vor öffentlicher Freigabe prüfen |

Siehe [Performance](development/PERFORMANCE_TARGETS.md), [Evaluation](development/TECHNICAL_EVALUATION.md), [Offene Fragen](OPEN_QUESTIONS.md).

01.4: Hashbuffer-Allokationen durch Streaming um ~69 % im 10k-Foundation-Step reduziert, p95 11,53ms. Full-frame Snapshot, Sortierung, restliche ~1,90 MB/Tick und GC, Map-/Combat-Latenzen/Clusterlast sowie Hardwarevariation bleiben Risiken. Keine neue verbindliche Lastgrenze; Profiling vor weiterem Optimieren.
