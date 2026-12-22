# Persistenz: Rules, Snapshot, Replay

REQ-SAVE-001–006. „Screenshot“ im frühen Vorschlag als Snapshot des Spielzustands verstanden, nicht Bilddatei. Menschenlesbar und interoperabel; Rules aus jeder passenden Datei exportierbar, z. B. neues Match unter gleichen Regeln, ohne alte Timeline fortsetzen zu müssen. Formatfamilie mit Version, Type-Discriminator und wiederverwendbaren Blöcken.

| Block | Rules | Snapshot | Replay |
|---|---|---|---|
| Format-/Engine-Version | ja (Schema/Kompatibilität) | ja | ja |
| Effective Rules/Hash | ja | ja | ja |
| Mod-Manifest/Hash/Load Order | optional | ja | ja |
| Match Setup/Seed | – | ja | ja |
| ECS-/Tick-/Allocator-/RNG-State | – | vollständig | initial + optional Checkpoints |
| Pending Jobs/Timers/Commands etc. | – | soweit relevant | initial/Checkpoints |
| Command Log | – | optional | ja |
| Analytics | – | optional separat | optional separat |

T03 hat einen einfachen versionierten, menschenlesbaren Snapshot und Replay mit Rules, leerem Modmanifest, Initialstate, Commands, PCG-Streams und Hashkette tatsächlich erzeugt (siehe [Beispieldateien](../../experiments/fixtures/T03/) und [T03](../development/evaluation/T03_DETERMINISM.md)). Kein produktives Schema, kein allgemeines Laden fremder Mods. T05 demonstriert verlustfreie 64-bit- und Fixed6-Strings, Effective Rules und Modmanifest, registrierte Mod-Component und Restore/Replay; [T05 Fixtures](../../experiments/fixtures/T05/). T06 testet TCP-Save bei Tick 60, Neulobby und Replay 120 mit [T06 Fixtures](../../experiments/fixtures/T06/). Keine finalen Formate; T03, T05, T06 bewusst separate Probes.

Snapshot: konsistent an definierter Tick-Grenze. Enthält alles, was weitere Simulation beeinflusst (auch Buffs, Wave-Spawns, Scheduler, Automationsvariablen, Ressourcenkonten/Bruchteile, RNG-Streams und ggf. Caches sofern nicht kanonisch rekonstruierbar). Nicht zwingend Kamera/UI/Transport; Neubesetzung über Lobby. Save/Load roundtrip muss Hash erhalten. Fehlende/inkompatible Mod oder Komponente führt zu erklärbarer Ablehnung (nicht still ignorieren). Modmanifest enthält Identität nicht automatisch DLL-Bytes; passende Mods müssen vorhanden/vertraut sein.

Replay: initialer State oder ausreichend definierte Setup+Seed+Engine-Version, geordnete tickgebundene autoritative Inputs. Optional Checkpoints für Seek; Playback muss denselben Verlauf rekonstruieren. Replay Takeover/Branching später (beliebigen Tick als Snapshot speichern, neue Timeline). Replays/Save auch als Debug-/Testszenarien. Replay aus geladenem Save braucht exakten Start-State.

JSON, optional komprimierter Container (dokumentierte Einträge, Limits und sichere Entpackung); große Maps/State durch kompakte aber dokumentierte persistierbare Repräsentationen statt Entity je Feld. Keine Behauptung, reines JSON für 100k Entities sei klein oder schnell. Kanonischer Hash unabhängig vom lesbaren Pretty Print. Eingaben aus Rules/Save/Replay validieren (Größen, Typen, Referenzen), robuste Schreibvorgänge (Vorschlag: temp file + atomarer Replace). T05 bevorzugt explizite System.Text.Json-Codecs über stabile IDs, kein freies CLR-TypeName-Deserialize. Vollständiges Format, Streaming und sichere Validierung noch spezifizieren.

Kompatibilität: während 0.x nur passende Simulations-/Mod-Version zuverlässig anstreben, keine pauschale Cross-Version-Garantie. Später gezielte Save-Migrationen; veränderte Logik kann Zukunftsverlauf verändern. Replay-Treue benötigt exakte Simulationsversion oder historische Implementierung. Versionierte Releases erhalten. Rules-Extraktion kann auch möglich sein, wenn Replay nicht mehr ausführbar ist, sofern Format verstanden wird.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/03_SUBSYSTEM_CONTRACTS.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

**02.3:** Produktives JSON-Snapshotformat v1 ist implementiert: [Wire-Format, Limits und Restore-Vertrag](../development/implementation/PHASE_023_SNAPSHOT.md). Checkpoint umfasst den derzeit vollständigen State, RulesHash, effective Rules und leeren Modmanifest; Runtime-Restore prüft Kompatibilität, Game-State, Wallets, Graph, RNG/Pending und Hash. Rules-Extraktion prüft ausschließlich Envelope und Rules, auch wenn State nicht ausführbar. Keine Replay-Datei.

**02.4:** Produktives Replay v1 mit Start-Snapshot (auch gespeicherter Tick >0), endTick, geordneten kanonischen Batches incl. leere und Gameplay-Rejects, StateHash je Grenze. Playback über SimulationMatch.Step und Hashvergleich. Extraction ohne Playback/Modaktivierung. [Wire-Format und Nachweise](../development/implementation/PHASE_024_REPLAY.md).
