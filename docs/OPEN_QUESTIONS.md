# Offene Fragen und bewusst vertagte Entscheidungen

Nur ausdrücklich markierte Teilentscheidungen sind getroffen; jeweilige Restfragen bleiben offen. Zeitpunkt bezeichnet geplanten Klärungspunkt, nicht harte Phase. Q-IDs stabil halten.

| ID | Frage | Klärung |
|---|---|---|
| Q01 | T01/T02-Basis vom Nutzer bestätigt: .NET 10/C#14, Godot 4.8 .NET, Arch 3.2.0; Linux-Probes bestanden. Nutzer-GUI v0.0.4 erfolgreich; Win64-Cross-Export validiert und Nutzer-Run v0.0.5 bestätigt; weitere Abhängigkeiten/Produkt-Builds offen | 01 ff. |
| Q02 | Stabile Spiel-IDs getrennt von ECS-Handle; Arbeitsbaseline uint64 monoton, Parent cascade, separate Ownership, SourceSnapshot, stable order; EntityId Value Type 01.1 und World-Vergabe/Liveness/Parent/Ownership/Team/Target/Attribution 01.2 umgesetzt; Component-Registry/Mod-Relationen, Transform-/Attachment-Details, reale Lastprofile offen; 01.4 synthetisches Lastprofil geprüft | 02/04 |
| Q03 | Arbeitsbaseline Fixed6/PCG32/30 TPS, canonical Batch/Tick-/Hashschema, checked/validation in Spezifikation; Fixed6/RateAccumulator/PCG32/Tick Value Types in 01.1 geprüft, Tick/Commands/State-Hash v1 und Motion in 01.3 geprüft; 01.4 volle Linux-Repeatability-Kette/10k synthetischer Stress geprüft, v0.1.2 Windows-Hashwerte durch Nutzer bestätigt; v0.1.3 Windows-Ausgabe/Hashes bestätigt; Rules-State-Identity v2 in 02.1 und Command/Wallet v3 in 02.2 geprüft, Nutzer v0.2.0 Windows bestätigt, produktive Gameplay-Grenzen, Mod-Identity/Threads offen | 02/04 |
| Q04 | T04-Vorschlag Grid/Flow Fields/A*/Spatial Grid, große Rebuilds und Cluster gemessen. Weltmaßstab, Feldgröße, tolerant/inkrementell/hierarchisch, Placement/Rotation, Profile/Clearance/Weights, deterministische Budgets offen | 00.4/Navigation/T08 |
| Q05 | T05 Merge-Patch-Vorschlag, arrays replace/null delete, stabile IDs, schemaVersion, typed Decimalstrings, Registry und JSON Schema erprobt. 02.1 produktives Rules-Schema v1/Hash, typed Registry, Defaults/Export/Patches validiert; 02.2 optionale Wallet/Deploy-Codecs, weitere Definitionstypen, Provenance/Kompatibilität/Editor offen | 00.4/T08 |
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
| Q24 | Snapshot v1 / staged Save und neue Session-Epoche 02.3, Replay v1 ab beliebigem Checkpoint 02.4 geprüft; Save-/Replay-Migrationen, Kompression/Checkpoints/Seek, Crash-Durability/Autosaves, weitere Formatrevision offen | Persistence |
| Q25 | Code-Lizenz Apache-2.0 entschieden; nur noch Assets, Docs, separate Rules-/Kartendaten, vollständige Third-party-Compliance und öffentliche Remote/Distribution offen | Nutzer / vor Veröffentlichung |
| Q26 | Nutzer-Hardware, Performancebudgets/RAM/VRAM/Netzwerklatenz, Zielwerte FPS/Tickzeit und Release-Build-Prüfung | T07/T08 CPU-Baseline; Nutzer meldet v0.0.4 50k fast 60 FPS informell; Hardware, integrierte Last, Budgets offen; v0.0.5 Export-Run bestätigt; 01.4 Linux-1k/10k-CPU-Baseline mit vollständigem Frame/Hash vorhanden; Nutzer-Windows 10k p95 5,649 ms, 1,90 MB/Tick, Hardware/Budgets/Gameplaylast offen |
| Q27 | Steam-Features/Provider, Publishing, Workshop-Abhängigkeiten; welche offizielle Mod-Stabilität | später |
| Q28 | GPU-Fluid skalierbar/Qualitätsfallback, 3D-Umstellung, Art Direction | spätes Grafikexperiment |

| Q29 | 03.1 single-threaded immutable frame projection, Adjacent-ID-Interpolation/New-Entity-Snap, Center-Culling/LOD, stable ID single pick geprüft; Teleport-/Threading-/Bounds-/LOD-Hysterese-/GPU- und Mehrfachauswahl offen | T07/Frontend |
| Q30 | xUnit v3 4.0.4 native Runner verifiziert; MTP/Windows-IDE, CI-Anbieter, Windows-Produktgates und Benchmarks auf vergleichbarer Hardware offen | T08/T09/01 |

## Nicht dringende Chancen

Endless, Observer/Join in Progress, Replay Takeover, Szenario-/Rules-Editor, Balance-Lab, physische oder visuelle Logik, Blueprints, mobile Goals, Team-Allianzen, Ressourcen-/Fähigkeitsverträge, zusätzliche Navigationsmodi. Nicht über die Roadmap hinaus als feste Zusagen behandeln.

Die [Spezifikation 00.4](specification/README.md) wählt technische Arbeitsbaselines, keine ungefragten endgültigen Gameplay-Lösungen. Q01/Q25/Q26 teilweise geklärt durch Nutzer, alle IDs und übrigen Fragen bewusst erhalten.

02.2: Lokale Zuordnung/Admission/Pause, shared Player und actor-payer diskrete Mehrressourcen-Kosten demonstriert. Q07ff. Netzwerk/Auth/Neubelegung, Pauseautorität, Economy-/Resource-/Ability-Policies bleiben offen; Fixture-Werte keine Gameplayentscheidung.
