# Offene Fragen und bewusst vertagte Entscheidungen

Nur ausdrücklich markierte Teilentscheidungen sind getroffen; jeweilige Restfragen bleiben offen. Zeitpunkt bezeichnet geplanten Klärungspunkt, nicht harte Phase. Q-IDs stabil halten.

| ID | Frage | Klärung |
|---|---|---|
| Q01 | T01/T02-Basis vom Nutzer bestätigt: .NET 10/C#14, Godot 4.8 .NET, Arch 3.2.0; Linux-Probes bestanden. Nutzer-GUI v0.0.4 erfolgreich; Win64-Cross-Export validiert, dessen Windows-Run und weitere Abhängigkeiten offen | 00.4/Nutzer |
| Q02 | Stabile Spiel-IDs getrennt von ECS-Handle; konkrete Repräsentation, Stable Order, Lifecycle, Position/Ownership-Inheritance noch offen; T05 Registry/DTO-Probe bestanden | 00.4/Foundation |
| Q03 | T03-Vorschlag 10⁶/int64/Int128, PCG32, Rechenreste, stabile Sequenzen, SHA-256. Grenzwerte, Stream-ID, Tick-/Hashschema, Error Handling, Windows/Threads/integrierte Mod-Tests noch offen; T05 Zahlstrings geprüft | T05/00.4/T08 |
| Q04 | T04-Vorschlag Grid/Flow Fields/A*/Spatial Grid, große Rebuilds und Cluster gemessen. Weltmaßstab, Feldgröße, tolerant/inkrementell/hierarchisch, Placement/Rotation, Profile/Clearance/Weights, deterministische Budgets offen | 00.4/Navigation/T08 |
| Q05 | T05 Merge-Patch-Vorschlag, arrays replace/null delete, stabile IDs, schemaVersion, typed Decimalstrings, Registry und JSON Schema erprobt. Produktionsschema/Provenance/Kompatibilität/Hash/Editor noch offen | 00.4/T08 |
| Q06 | T05 flache dynamische Component mit typed Codec und Freeze geprüft. Vollständige Mod-API, Abhängigkeiten/Loadorder/Transitive Hashes, Trust UX/Isolation (kein Sandboxversprechen), Harmony, visuell vs Sim offen | 00.4/T09/Modding |
| Q07 | T06 Lockstep/TCP-Loopback, gemeinsame Spielersteuerung, Pause und Save-Neulobby erprobt. Produktions-Input-Delay/Pipeline, Late Commands, Discovery/Internet/NAT/Relay, Auth/TLS/RateLimits, Timeouts/Host-Abbruch/Live-Reconnect/Resync und Transportwahl offen | 00.4/Netzwerk |
| Q08 | Wer darf global pausieren/fortsetzen, Commands während Pause, Speed-Change, Ready im Multiplayer | Session/Waves |
| Q09 | Verhalten unbesetzter Player beim Laden/Laufen (Auto-Verteidigung, anderer Controller, Sperre), Live Join später; zusätzliche Player-Entities nach Lade-Lobby? | Multiplayer |
| Q10 | Sieg-/Goal-Loss-Regeln pro Player/Team, mehrere Goals, HQ-Prüfzeitpunkt, Niederlagenfolge für Ressourcen, neutrale Restobjekte und Teilnehmer | Gameplay |
| Q11 | Wave complete bei Leak/Despawn, erste/letzte Wave, Ready-Kreis inkl. Abbruch, Überlappungsphase und Sequenz-Scope | Waves |
| Q12 | Kill-Reward Default (Last Hit vs. Team Split), anteilig/Rundung, Support-Boni und Belohnungen bei Besitzerwechsel; Wave Bonus/passives Gold | Economy |
| Q13 | Ressourcenmangel, Speicherüberlauf/Kapazitätsverlust/Prio, Flow-Rundungsrest und negative Mengen | Economy |
| Q14 | Queue-Länge, Kostenzeitpunkt (Vorschlag bei Auftrag), Stornierung/Refund, volles Lager, Zerstörung/Transfer von Producer und fertigen Produkten | Production |
| Q15 | Bauzone/Radius genaue Semantik (Anker vs. gesamter Footprint, Providerzugriff, bestehende Gebäude bei Wegfall); Bau auf Fixed Route/über aktiven Gegnern | Construction |
| Q16 | Juggling/Verkaufsexploits, Abbruch/Verkaufsbasis, Verschenken des letzten HQ/Regeln | praktische Mazing-Tests |
| Q17 | Schild/Rüstung/Resistenz-/Schadensreihenfolge, Schadensarten/Crits, Quelle/Owner bei Projektilen, eigene Mauer vs. eigene Projektile, Zielprioritäten/Tie-Break | Combat |
| Q18 | Modifier Stacking/Refresh/Order/Clamp/Aura-Lifetime, Scope und Trigger-Zyklen, granting/revocation | Buff/Tech |
| Q19 | Konkrete Fraktionen, Mechaniken, Balancing, Karten/QoL, Kombinationen prüfen und Empfehlungen | Content |
| Q20 | Teams/Diplomatie dynamisch ja/nein; Handelsbedingungen (Güter, Kosten, Zustimmung, Kapazität, Fristen, Ownership-/Tech-Folgen) | Trade/Multiplayer |
| Q21 | Auswahlgruppen/Prio, gemischte Selection, Slot-Konflikte, Hotkeys, semantisch gemeinsame Parameter/Batch-Commands | UI |
| Q22 | Statistikdefinitionen, Overkill, Attribution über Besitzwechsel, Analyse-Sampling und Budget, History nach Zerstörung | Stats |
| Q23 | Automation: Kontrollmodell, Programme je Player/Entity, Sensoren, Regionen, Budgets, Signalzeit, Zyklen, Logikform/DSL, Import/Export und Berechtigungen | später/experimentell |
| Q24 | Save-Migrationen und Replay-Historie, Kompression/Checkpoints/Seek, Snapshot-Atomicity, Formatrevision | Persistence |
| Q25 | Open-Source-Lizenz (Apache-2.0 Empfehlung, MIT/MPL/GPL Alternativen), Assets separat, vollständige Third-party-Compliance, öffentliche Remote/Distribution | Nutzer / vor Veröffentlichung |
| Q26 | Nutzer-Hardware, Performancebudgets/RAM/VRAM/Netzwerklatenz, Zielwerte FPS/Tickzeit und Release-Build-Prüfung | T07/T08 CPU-Baseline; Nutzer meldet v0.0.4 50k fast 60 FPS informell; Hardware, integrierte Last, Budgets, Export-Run offen |
| Q27 | Steam-Features/Provider, Publishing, Workshop-Abhängigkeiten; welche offizielle Mod-Stabilität | später |
| Q28 | GPU-Fluid skalierbar/Qualitätsfallback, 3D-Umstellung, Art Direction | spätes Grafikexperiment |

| Q29 | Read Model Ownership/Threading, Interpolations-/Teleportsemantik, Bounds statt Center, LOD-Übergänge/GPU und Auswahl | T07/Frontend |
| Q30 | Unit-Testframework/Runner-Version, CI-Anbieter, reale Windows-Gates und Benchmarks auf vergleichbarer Hardware | T08/T09/01 |

## Nicht dringende Chancen

Endless, Observer/Join in Progress, Replay Takeover, Szenario-/Rules-Editor, Balance-Lab, physische oder visuelle Logik, Blueprints, mobile Goals, Team-Allianzen, Ressourcen-/Fähigkeitsverträge, zusätzliche Navigationsmodi. Nicht über die Roadmap hinaus als feste Zusagen behandeln.
