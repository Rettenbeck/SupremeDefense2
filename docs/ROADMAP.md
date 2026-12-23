# Roadmap

Meilensteine, nicht starrer Wasserfall; Reihenfolge und Teilumfänge bei Iterationsstart abstimmen. Versionsnummer nach v0.0.0 noch nicht verbindlich. Architektur früh auf spätere Ziele vorbereiten, Features erst bei konkretem Bedarf bauen.

| Phase | Ergebnis | Status |
|---|---|---|
| 00.1 | Vision, Grundarchitektur | konzeptionell abgestimmt |
| 00.2 | Gameplay-Anforderungen und Domänenmodell, Tags/Automation ergänzt | konzeptionell abgestimmt |
| 00.2.1 / v0.0.0 | initiales Dokumentations-Repo | abgeschlossen |
| 00.3.1 / v0.0.1 | T01 Runtime/Godot, T02 ECS: Recherche, Spikes und ADR-Vorschläge | abgeschlossen; Basis bestätigt, Windows-/Lastgates offen |
| 00.3.2 / v0.0.2 | T03 Determinismus und T04 Navigation/Spatial Index, ADR-Vorschläge | durchgeführt; globale Rebuild-/Cluster-/Windows-Gates offen |
| 00.3.3 / v0.0.3 | T05 Rules/Serialisierung/Mods und T06 Netzwerk | durchgeführt; Mod-Sicherheit/API, Input-Delay/Transport/Windows offen |
| 00.3.4 / v0.0.4 | T07 Rendering und T08 Test-/Benchmark-Infrastruktur | durchgeführt; Nutzer-GUI v0.0.4 erfolgreich, integrierte Last/CI offen |
| 00.3.5 / v0.0.5 | T09 Build, Distribution und Lizenz | durchgeführt; v0.0.5 Windows-Start und Code-Lizenz vom Nutzer bestätigt, CI offen |
| 00.4 / v0.0.6 | technische Spezifikation, ADRs, priorisierte Akzeptanzkriterien | durchgeführt; [Spezifikation](specification/README.md) |
| 01 / v0.1.x | Simulation Foundation (ECS, IDs/Relations, Tick, Mathematik/RNG, Headless) | abgeschlossen v0.1.3 F01–F20; v0.1.0–v0.1.3 Windows-Smoke bestätigt, Phase 02 freigegeben; [F01–F20](specification/04_IMPLEMENTATION_PLAN.md) |
| 02 / v0.2.x | Rules, Commands, Persistence, Replay, State Hash | lokale Gates abgeschlossen; 02.1–02.3 Nutzer bestätigt; 02.4 Replay v0.2.3 Nutzer-Windows-Abnahme bestätigt |
| 03 | einfacher grafischer Prototyp, Karte, Kamera/Zoom, Auswahl/Inspector | 03.1 v0.3.0 lokal geprüft; Windows-GUI offen, 03.2 Selection/Inspector/Actions geplant |
| 04 | Tower Defense Vertical Slice mit beiden Pfadmodi, Waves, Kampf, Ökonomie/Bauen, Sieg/Niederlage | geplant |
| 05 | Netzwerk: LAN/Internet, Shared Player, Saved Game Lobby, Reconnect-Basis | geplant |
| 06 | zweite fundamental andere Fraktion, Technologien, mobile Verteidiger, Transfers/Tower War, Auto-Cast/Stats | geplant |
| 07 | Mod API, Tools, Rules/Karteneditor, Kompatibilitätsprofile, Handel | geplant |
| 08 | Skalierung und Grafikexperimente, GPU-Fluids, ggf. 3D; fortgeschrittene Automation iterativ | geplant/experimentell |
| 09 | optionale Steam-/Workshop-Integration und Distribution | langfristig |

Determinismus-/Mehrinstanz-Tests bereits vor Netzwerkphase; Navigation/Performance-Spikes in 00.3. First Playable nicht bis zur gesamten Roadmap aufschieben. Evaluierungsumfang je technischem Risiko.

## First Playable – vorgeschlagene Referenz

Eine einfache Fraktion, zwei kleine Karten (Mazing + Fixed Route), ein HQ und separates Goal, 3 Turmtypen (Kanone, schnell schießend, Verlangsamung), 3 Gegnertypen (normal, schnell, robust), Mauern und blockierbare Geschosse, Gold/Energie, einfache Produktion/Queue/Lager, waves + verschiedene start options möglichst stufenweise, auswählbare Prioritäten, Sieg/Niederlage. Basis-Inspector/Statistiken, Strategic Zoom, Command Panel mit stabilen Slots, Auswahl, Rules Export/Patch, Save/Load/Replay. Kein endgültig definiertes Content/Balancing. Umfang auf sukzessive testbare Teil-Meilensteine aufteilen. Nachweis durch spielbare vertikale Schleife und deterministische Tests, nicht durch große Demos.

Nicht First Playable: mehrere ausgereifte Fraktionen, komplexes PvP, vollständige Mod API, Handelssystem, volle Auto-Programmierbarkeit, 3D/Fluids, Steam. Netzwerkgrundfähigkeit im Core von Anfang an testen, komplette Net-UI nach erster spielbarer Version. Konkrete Implementierung mobiler Einheiten nach Basis.

## Priorisierung

- Fundament: ECS, IDs, Determinismus, Rules, Command-Validation/Permissions, Persistenz/Hash, Semantik und Navigation/Spatial.
- Gameplay: Ziele/Wellen, Placement/Produktion, Wirtschaft/Kampf/Buffs, dynamische UI/Inspector/Stats.
- Erweiterung: Multiplayer, zweite Fraktion, hybride Ownership, Tower War, mobile Einheiten, Auto-Cast und umfangreichere Technologien.
- Langfristig: Ingame-Regellogik/Blueprints, Szenario-/Rules-Editor, Balance-Lab, Trade-Verträge, Replay Takeover, Live Join in Progress, Grafikexperimente, Steam.

## Foundation – geplante Releases

01.1 v0.1.0 – Core/Headless/Test-Solution, numerische Typen und RNG. 01.2 v0.1.1 – Arch World/IDs/Relationen/Lifecycle. 01.3 v0.1.2 – Tick/Sample-Commands/Hash/immutable Views. 01.4 v0.1.3 – Repeatability-/Stress-/Cross-Process-Gates. Detaillierte Nichtziele und Kriterien im [Implementierungsplan](specification/04_IMPLEMENTATION_PLAN.md). Keine leeren Architekturprojekte auf Vorrat.

**v0.1.0 geliefert:** [Foundation 01.1](development/implementation/PHASE_011_FOUNDATION.md). **v0.1.1 geliefert:** [ECS Foundation 01.2](development/implementation/PHASE_012_ECS.md); beide Windows-Smokes Nutzer bestätigt. **v0.1.2 geliefert:** [Simulation Loop 01.3](development/implementation/PHASE_013_SIMULATION.md) F12–F16. Kein Tower-Defense-Gameplay oder Persistence. **v0.1.3 geliefert:** [Foundation Validation 01.4](development/implementation/PHASE_014_VALIDATION.md) F17–F20 und Nutzer-Windows-Abnahme bestätigt. **v0.2.0 geliefert:** [Rules Foundation 02.1](development/implementation/PHASE_021_RULES.md); Nutzerabnahme bestätigt. **v0.2.1 geliefert:** [Session & Commands 02.2](development/implementation/PHASE_022_SESSION.md); Nutzerabnahme bestätigt. **v0.2.2 geliefert:** [Snapshot & Restore 02.3](development/implementation/PHASE_023_SNAPSHOT.md); Nutzerabnahme bestätigt. **v0.2.3 geliefert:** [Replay 02.4](development/implementation/PHASE_024_REPLAY.md); nächste Iteration 03.1 produktiver Godot-Client nach Nutzerabnahme.

**v0.3.0 geliefert:** [Client 03.1](development/implementation/PHASE_031_CLIENT.md), Nutzerabnahme v0.2.3 bestätigt. 03.2 nach Windows-Test.
