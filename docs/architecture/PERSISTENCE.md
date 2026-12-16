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

Snapshot: konsistent an definierter Tick-Grenze. Enthält alles, was weitere Simulation beeinflusst (auch Buffs, Wave-Spawns, Scheduler, Automationsvariablen, Ressourcenkonten/Bruchteile, RNG-Streams und ggf. Caches sofern nicht kanonisch rekonstruierbar). Nicht zwingend Kamera/UI/Transport; Neubesetzung über Lobby. Save/Load roundtrip muss Hash erhalten. Fehlende/inkompatible Mod oder Komponente führt zu erklärbarer Ablehnung (nicht still ignorieren). Modmanifest enthält Identität nicht automatisch DLL-Bytes; passende Mods müssen vorhanden/vertraut sein.

Replay: initialer State oder ausreichend definierte Setup+Seed+Engine-Version, geordnete tickgebundene autoritative Inputs. Optional Checkpoints für Seek; Playback muss denselben Verlauf rekonstruieren. Replay Takeover/Branching später (beliebigen Tick als Snapshot speichern, neue Timeline). Replays/Save auch als Debug-/Testszenarien. Replay aus geladenem Save braucht exakten Start-State.

JSON, optional komprimierter Container (dokumentierte Einträge, Limits und sichere Entpackung); große Maps/State durch kompakte aber dokumentierte persistierbare Repräsentationen statt Entity je Feld. Keine Behauptung, reines JSON für 100k Entities sei klein oder schnell. Kanonischer Hash unabhängig vom lesbaren Pretty Print. Eingaben aus Rules/Save/Replay validieren (Größen, Typen, Referenzen), robuste Schreibvorgänge (Vorschlag: temp file + atomarer Replace). Konkretes System.Text.Json-Polymorphie-/Mod-Typregister evaluieren.

Kompatibilität: während 0.x nur passende Simulations-/Mod-Version zuverlässig anstreben, keine pauschale Cross-Version-Garantie. Später gezielte Save-Migrationen; veränderte Logik kann Zukunftsverlauf verändern. Replay-Treue benötigt exakte Simulationsversion oder historische Implementierung. Versionierte Releases erhalten. Rules-Extraktion kann auch möglich sein, wenn Replay nicht mehr ausführbar ist, sofern Format verstanden wird.
