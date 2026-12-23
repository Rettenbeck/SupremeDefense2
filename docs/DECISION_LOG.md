# Decision Log

Konzeptionelle Beschlüsse und vorläufige Präferenzen aus den bisherigen Runden. A = abgestimmt, V = Vorschlag, Z = Ziel, X = Experiment, O = offen. Keine technische Bibliothekentscheidung ohne Evaluierung. Technische ADRs werden ab 00.3 erstellt.

| Entscheidung | Status | Begründung / Konsequenz | Anforderungen |
|---|---|---|---|
| D001: Neustart in C#, Windows x64, Open Source | A | Produktivität, Serialisierung, Modding; alter C++-Code nur Referenz. Lizenz D040. | REQ-PROJ-001, 003, 004 |
| D002: Eigenständiger Simulationskern, Godot (T01 bestätigt) | A | Headless Tests, austauschbare Darstellung, 2D→3D ohne vollständigen Sim-Neubau. Frontendversion siehe D031; Windows offen. | REQ-SIM-005, REQ-PROJ-005 |
| D003: Parent strukturell, nicht Ownership | A | Korrigiert frühere Skizze Welt→Team→Spieler→Turm. Spieler/Team/Besitz nicht durch Parent; eine Waffe kann an Turm gebunden sein, Geschoss lebt unabhängig. | REQ-ECS-001–004 |
| D004: kompakte Terrain-/Navigationsdaten | A/V | 16,78 Mio. Felder nicht als einzelne Entities; Chunk-Layout noch prüfen. | REQ-ECS-004, REQ-PERF-002 |
| D005: deterministische Simulation und Commands | A | Grundvoraussetzung für Replays und Lockstep; später schwer nachrüstbar. Fixed-Point, fester 30-TPS-Tick, RNG-Streams und Hash Kandidaten. | REQ-SIM-001–006, REQ-CMD-001 |
| D006: Standard-Rules eingebettet | A/V | Nutzer meinte Absicherung gegen versehentlichen Dateiverlust, nicht zwingend C#-hartcodiert; eingebettetes JSON und Registry bevorzugt, Export jederzeit. | REQ-RULE-001–004 |
| D007: PvE zuerst, Tower War sekundär, mobile Verteidigung | A | Strategie statt Micro; automatische Zielwahl, kein klassischer RTS-Angriff. | REQ-GAME-001–004 |
| D008: dediziertes Goal getrennt vom HQ | A | Gemeinsam ein Ziel verteidigen möglich, HQ sichert Spielerexistenz. Gegner Leck-Schaden + Despawn, nicht belohnter Kill. | REQ-GAME-005, REQ-WAVE-001–002 |
| D009: Wave-Startmodi | A | Vier explizite Varianten, Bauen grundsätzlich auch währenddessen, individuell einschränkbar. | REQ-WAVE-003–006, REQ-BUILD-002 |
| D010: Einzelkarte, flach, kein Fog of War | A | Weniger Komplexität, mehrere Bereiche statt Multi-World; keine Krater/Terrainerschaffung. | REQ-MAP-001–003, REQ-GAME-008 |
| D011: Mazing + Fixed Route, Blockade ablehnen, Überlappung | A | Pathing valide halten, günstiger ohne Gegner-Gegner-Kollision. Juggling nicht pauschal verbieten. | REQ-NAV-001–003, REQ-BUILD-010 |
| D012: unabhängige Placement Grids und Bauflächen | A | Einzelne Gebäude unterschiedliche Raster/Footprints, konfigurierbare Regionen und radiale Provider ermöglichen Fraktionsunterschiede. | REQ-BUILD-001–003 |
| D013: Vorproduktion/Queue/Lager | A | Ein Job gleichzeitig, mehrere Aufträge nacheinander, fertig lagern; keine frühen Baustellen. Zahlungs-/Abbruchdetails offen/teilweise Vorschlag. | REQ-BUILD-005–009 |
| D014: Gold universell, andere Ressourcen fraktionsspezifisch | A | Gemeinsame Ökonomie mit frei definierbaren Flüssen/Kapazitäten; diskrete Vollkosten vs. laufender Verbrauch. | REQ-ECO-001–006 |
| D015: Kill-Belohnung konfigurierbar | A | Nutzer nennt unerwünschtes Last-Hit-Snowballing aus früherer TD-Erfahrung; Team Split explizit sinnvoll, genaues Default offen. | REQ-ECO-002 |
| D016: komplexer Kampf, kein Friendly Fire | A | Eigene Mauer darf technisch separat Schüsse blockieren; Schadenstypen, Resistenzen/Schilde, freischaltbare Zielprioritäten. | REQ-COMBAT-001–006 |
| D017: Hybride Fraktionen durch Besitztransfer | A | Fraktion initiale Ausstattung, nicht starre Klassenlogik; Technologien auf mehreren Scopes, eigener Verkauf/Verschenken je Definition. | REQ-FACTION-001–002, REQ-TECH-001, REQ-BUILD-004 |
| D018: Teilnehmer != Ingame-Spieler | A | Gemeinsame Steuerung, neue Lobby aus Save, keine Bindung an Originalmenschen; initial gleiche Rechte. | REQ-NET-003–004 |
| D019: Gameplay-Permission != Besitz | A | Feind/Team/neutrale Spieler dürfen ggf. Aktionen auslösen; separater Kostenträger. | REQ-CMD-003–004 |
| D020: serverkoordinierter Lockstep mit Snapshot-Support | V | Wenig Command-Daten statt Entity-State-Streaming, Replay-kompatibel; Desync-/Latenzrisiko prüfen; Dedicated Host optional. | REQ-NET-002, 005–006 |
| D021: menschlich lesbare Snapshots/Replays | A | Regeln und Mods immer dokumentieren, Rules wieder extrahierbar; Engine-Version nötig, Replay-Migration nicht garantiert. | REQ-SAVE-001–005 |
| D022: Modding-Ebenen, sichere Code-Installation | A | Data Mods, API, Harmony; offene Engine nicht gleich beliebige genreübergreifende Garantien. | REQ-MOD-001–004 |
| D023: Tags/Capabilities/Requirements/UI separat | A | Semantische Zusammenhörigkeit und Kompatibilität, keine falsche Ableitung von Fähigkeiten aus Tags; stabile Slots. | REQ-SEM-001–003, REQ-UI-002 |
| D024: Transparente Statistiken und Optimierung | A | Werteherkunft, Kill-/Schaden-/Ressourcen-Statistiken, Support-Analyse, keine Pflicht für Einsteiger. | REQ-UI-004, REQ-STAT-001–003 |
| D025: Automatisierung als Identitätschance | A/X | Auto-Cast/Regeln befürwortet; Logikcomputer, visuelle/physische Programmierung, DSL experimentell, keine Turing-Pflicht. | REQ-AUTO-001–004 |
| D026: einfache Grafik zuerst, voller Kartenzoom | A/X | Strategic Zoom und kosmetische Explosionen; GPU-Fluids später, 3D optional. | REQ-GFX-001–003 |
| D027: 4096² / 10k Gegner / 8 Teilnehmer | Z | Nutzer explizit vorläufig gewählt, nicht harte Limits. 30 TPS nur Vorschlag. | REQ-PERF-001, REQ-SIM-002 |
| D028: Dokumentation vor Evaluierung | A | Nutzer möchte Kontextverlust vorbeugen; Phase 00.2.1 vor 00.3, vollständiges ZIP und fortlaufende Doku. | REQ-PROJ-002 |
| D029: Regelbasierter Handel | V | Ressourcen und Ownership Transfers zuerst; Angebote atomar und später dauerhafte Verträge, konkrete Bedingungen offen. | REQ-TRADE-001–003 |
| D030: Keine Versionsgarantie in Frühentwicklung | V | Replay hängt von exakter Sim-Version ab; spätere Migrationen möglich, historische Releases behalten. | REQ-SAVE-005 |
| D031: Runtime C# 14/.NET 10/Godot 4.8 .NET | A | Aus offizieller Dokumentation und Linux-Integrationsprobe belegt; Nutzer bestätigt am 18.12.2026; Win-x64-Cross-Export T09 bestanden, Export-Run v0.0.5 durch Nutzer bestätigt. | REQ-PROJ-005, REQ-SIM-005 |
| D032: Arch 3.2.0 als Basis | A | Nutzer bestätigt 18.12.2026; Headless-/Godot-Spikes, Vergleich, DLL-Komponententest; eigene stabile IDs/State/Ordnung, kein Hot Reload-Versprechen. | REQ-ECS-005, REQ-SIM-006, REQ-MOD-001 |
| D033: Fixed Tick, dezimales int64/Int128, PCG32, kanonischer Hash | V | T03 600-Tick-Hashkette, Replay/Restore, Rechenrest und RNG-Vektor; Wertebereiche, T05 und Windows offen. | REQ-SIM-002–006, REQ-SAVE-001/002 |
| D034: Grid/Flow Fields, Fixed Route, A* und Spatial Buckets | V | T04 korrekt; globale Rebuilds und Cluster teuer. Regional nur bei gültiger Domain, deterministische Arbeitsbudgets/Hierarchie noch nicht implementiert. | REQ-NAV-001–005, REQ-PERF-002 |
| D035: System.Text.Json, eingebettete Rules, Merge-Patches, stabile Codec-Registry | V | T05 mit 2 Patches und tatsächlich geladener Mod-Component; exakte JSON-Zahlstrings und kanonischer Hash. API/Schema/Trust/Dependencies nicht final. | REQ-RULE-001–004, REQ-MOD-001–004, REQ-SAVE-001–004 |
| D036: Serverkoordinierter Lockstep / unabhängige Transportreferenz | V | T06 reale 8 TCP-Loopback-Clients, Pause/Shared Player/Save/Replay, künstliche Delay/Drop, Desync. Per-Tick-Barrier bei WAN ungeeignet; endgültiger Transport/Input Delay/Security offen. | REQ-NET-001–006, REQ-CMD-001–004 |

| D037: Read Model, Strategic Zoom, Culling/LOD und MultiMesh | V | T07 180 Oraclefälle und Headless 1k/10k/50k, adaptive Scan/Chunk-Planung; Nutzer-GUI v0.0.4 erfolgreich (50k fast 60 FPS informell); kein integrierter GPU-/Performance-Nachweis; Layout/LOD offen. | REQ-GFX-001–003, REQ-UI-001/004, REQ-PERF-002 |
| D038: unabhängiger Prozess-Harness und Szenario-Benchmarks | V | T08 42 Schritte in Debug/Release, Exit/Marker/Timeout, JSON/JUnit/Rohsamples; Produkt-Unitframework/CI/Windows offen. | REQ-TEST-001–002, REQ-SIM-006 |
| D039: Separate Source-/Binary-Releases, gelockter Godot-Export und Hashmanifest; Steam optionaler Adapter | V | T09 Win64-Cross-Export, Linux-Release-Smoke, 42/42 Regression; keine öffentliche Freigabe/Signatur, Windows-Laufzeit v0.0.5 Nutzer bestätigt, Code-Lizenz D040. | REQ-PROJ-002–006, REQ-TEST-001–002 |

| D040: Apache-2.0 für eigenen Programmcode | A | Nutzer bestätigt nach v0.0.5; Assets/Docs/Daten und öffentliche Veröffentlichung separat. ADR 0011. | REQ-PROJ-004/006 |
| D041: Windows Rendering-Lab v0.0.5 Run | A | Nutzer berichtet ausführbare Dateien laufen problemlos; informeller Laufzeitnachweis, keine vollständige Plattformtestmatrix. | REQ-PROJ-003/005, REQ-TEST-001 |
| D042: Produktions-Arbeitsbaseline 00.4 (ADR 0010) | V | Aus T01–T09; konkrete Module, monotone IDs, single-writer Tick, Fixed6/PCG32, canonical Batch/Hash, Subsystemgrenzen. Technische Details reversibel, Produktionsgates offen. | REQ-ECS-001–005, REQ-SIM-001–006, REQ-CMD-001–004 |

| D043: 01.1 produktive primitive Semantik und xUnit v3 | V | Fixed6 strikte ASCII-Parse-Grammatik, signed Rate-Rest als immutable State, checked Tick/Index, PCG32; xUnit v3 4.0.4 nativer Runner geprüft; keine stabile öffentliche API. 73 Tests Debug/Release. | REQ-SIM-002–005, REQ-TEST-001 |
| D044: 01.2 ECS-Lifecycle und Referenzpolitik | V | Arch intern; immutable DTOs, monotone IDs mit reserviertem MaxValue-watermark; validierter explicit-ID-Restore; Player/Team strukturell Root, inherits nur mit Parent, Live-Targets/Owner/Teams clear bei deren explizitem Destroy, historischer SourceSnapshot bleibt; query intents (source ID, local sequence) an Barriere, fehlerhafter Callback verwirft Queue; Nutzer bestätigt v0.1.0 Windows-Run. | REQ-ECS-001–005, REQ-SIM-004/005, REQ-PROJ-002/005 |

| D045: 01.3 Step-/Marker-/StateHash-Vertrag | V | Nutzer bestätigt v0.1.1 Windows-CLI. S0 bootstrap, nächste Ticks versiegelter Batch, positive unique ascending seq, typed batch vs command rejection; one deploy/source/tick, PCG copy-plan-apply, per-axis signed movement rest. Echo deferred to t+1; immutable last committed frame, fault-stop. SHA-256 v1 namespaced type/order, shared field diff; sample-only, Version nicht öffentliche API. | REQ-SIM-001–006, REQ-CMD-001/003/004, REQ-GFX-002, REQ-TEST-001 |

| D046: 01.4 vollständige Hashketten, Streaming-Hash und Last-Baseline | V | Nutzer bestätigt Windows v0.1.2. Unverändertes kanonisches v1-Format in 16 KiB Blöcken hashen, Dump ohne Bytepuffer, vollständig immutable Frames beibehalten; 1k/10k Bewegung + Relations-Fixture mit realem Step, unabhängige Oracle-Ketten. Kein Performanceversprechen, Restallokationen und reale Gameplay-/Windows-/Threadmessung offen. | REQ-SIM-001–006, REQ-PERF-001–002, REQ-TEST-001–002 |

| D047: 02.1 Rules-Format/Registry und State-Identity | V | Embedded defaults/schema, strict typed JSON, explicit ordered merge mit protected root id/schemaVersion, immutable RulesPackage und Normalisierung; DefinitionBootstrap in produktiver World, DefinitionId erhalten, Rules-StateHash schema 2 (legacy 1 unverändert). Nur Fixture-Typen und Schutzlimits; keine public Mod API, Migration oder Gameplay-Festlegung. Nutzer v0.1.3 Windows-Hashes und Bench bestätigt. | REQ-RULE-001–004, REQ-ECS-001–005, REQ-SIM-004/005, REQ-TEST-001/002 |

| D048: 02.2 lokale Session-/Command-/Wallet-Baseline | V | Nutzer v0.2.0 Windows bestätigt inkl. Custom Rules. Separate ParticipantId und Player; feste Bindings, local trusted adapter, Host-Receipt ≠ Gameplay-Receipt, monotone ClientSeq + next-tick Queue; host pause authority/queue freeze. core:wallet/deploy, actor zahlt, typed Permission Owner/Team/Enemy/AnyPlayer, atomare Kosten + Spawnplanung, v3 StateHash, v1/v2 gleich. Ein Fixture-Command, keine endgültigen Rollen-, Resource-/Ability- oder Netzwerk-/Persistenzverträge. | REQ-CMD-001–004, REQ-NET-003, REQ-ECO-003–005, REQ-SIM-001–006, REQ-TEST-001/002 |

| D049: 02.3 Snapshot- und Restore-Baseline | V | Nutzer v0.2.1 Windows bestätigt. Immutable Checkpoint, explizite versionierte Codecs, eingebettete effective Rules, leerer Modmanifest, validierter neuer ECS-State und Hash vor Freigabe, staged Schreiben, Rules separat extrahierbar; neue Session-Epoche ohne unversiegelte Requests/Pause. Schutzlimits und Schema vorläufig; keine Migrations-/Authentizitäts-/Crash-Durability-Garantie. | REQ-SAVE-001/003/004, REQ-NET-004, REQ-SIM-004/005, REQ-TEST-001/002 |

| D050: 02.4 Replay v1 | V | Nutzer v0.2.2 Windows/GitHub bestätigt. Vollständiger Start-Snapshot, lückenlose committed Batches mit StateHash/declared endTick; explizite versionierte Command-Codecs, Replay-Playback nur beim produktiven SimulationMatch, fail-first Hashdiagnose, Rules separat extrahierbar. Keine UI-/Session-/unversiegelten Eingaben, keine Modaktivierung, Signatur oder Migration. Limits vorläufig. | REQ-SAVE-002/003/004, REQ-SIM-004/005, REQ-TEST-002 |

| D051: 03.1 produktiver Godot-Client und Read Model | V | Nutzer v0.2.3 inkl. Replay-Manipulation bestätigt. SD2.Presentation projiziert immutable committed frames; ClientScenarioSession treibt reale LocalSession (30 TPS); Godot Process ist reine Darstellung. Camera/LOD/Pick mit stabilen IDs, separate MultiMeshes; 601 Hashes Headless-Direktbatches vs Client, 30/120 Callback-Smoke. Testkarte und LOD-Werte vorläufig, kein Gameplay/UI-Vertragsfreeze. | REQ-GFX-001–002, REQ-UI-001/004, REQ-SIM-005/006, REQ-TEST-001–002 |

## Verbindlichkeit

D001–D028 sind nicht durchgängig technische Endentscheidungen: gemischte Einträge enthalten ausdrücklich Kandidaten (V/Z/X). A bedeutet konzeptionell abgestimmt, nicht implementiert. Die letzten Nutzerkommentare bestätigen nicht ausdrücklich kommentierte Ideen als Richtung; offene Bezahl-, Ressourcenmangel-, Netzwerk-, Kompatibilitäts- und UI-Details bleiben offen. Konkrete IDs in dieser Datei verweisen teilweise abgekürzt auf den jeweiligen Katalogbereich.
