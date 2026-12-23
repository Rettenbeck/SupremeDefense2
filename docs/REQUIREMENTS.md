# Anforderungskatalog

Stand v0.2.1. Jede ID identifiziert eine Anforderung oder eine explizit dokumentierte Zielvorstellung; IDs bleiben stabil. **Status:** A = abgestimmt (konzeptionell, noch kein Nachweis), V = Vorschlag zur technischen Umsetzung oder Priorisierung, Z = vorläufiges Ziel, X = experimentelle Option, O = offene Entscheidung. **Priorität:** F = Fundament, P = First Playable, E = spätere Erweiterung, L = langfristig. Prioritäten sind Roadmap-Vorschläge, nicht endgültige Releaseverpflichtungen. **Implementierungsstatus aller Anforderungen:** nicht als Gameplay implementiert (v0.2.1 enthält produktive Foundation-Primitive, ECS World/IDs/Relationen/Lifecycle, fixed-tick Sample-Commands/Movement/Hash, volle Repeatability-/synthetische Stressgates, immutable Rules mit Import/Export/Merge/Hash und echten ECS-Definitionen/Children lokale Session/Shared-Player/Command-Pipeline mit exemplarischen Wallets/Permissions/atomaren Kosten/Deploy sowie T01–T09-Experimente, keine spielbare Engine). Fachdetails und Ausnahmen stehen in den verlinkten Dokumenten; bei folgenreichen Details gelten die offenen Fragen.

## Projekt und Spielkern

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-PROJ-001 | A | F | Name Supreme Defense 2; eigenständiger Neustart, keine Portierung des Altprojekts als Pflicht. |
| REQ-PROJ-002 | A | F | KI implementiert, Nutzer testet; iterative vollständige Repository-Releases, Git, Dokumentation als Projektgedächtnis. |
| REQ-PROJ-003 | A | F | C# bevorzugt; Windows x64 als erste/offizielle Zielplattform ausreichend; VS Code beim Nutzer. |
| REQ-PROJ-004 | A | F | Open Source: Apache-2.0 für eigenen Programmcode bestätigt; keine fremden Inhalte ungeklärt übernehmen; separate Daten/Assets/Docs und öffentliche Veröffentlichung offen. |
| REQ-PROJ-005 | A | F | Nutzerbestätigte Runtime-/Frontend-Basis nach T01: .NET 10 LTS, C# 14, SDK 10.0.405, Godot 4.8 .NET; Windows-x64-Export v0.0.5 statisch validiert und vom Nutzer erfolgreich gestartet. |
| REQ-PROJ-006 | A | L | Steam-Fähigkeit interessant/optional; Offline und LAN nicht von Steam abhängig machen. |
| REQ-GAME-001 | A | P | PvE Tower Defense im Zentrum, individuell oder kooperativ mit gemeinsamen Zielbereichen. |
| REQ-GAME-002 | A | E | Tower War: Gegner an andere Spieler senden, z. B. Ability eines Sendebauwerks; kein allgemeines RTS-PvP nötig. |
| REQ-GAME-003 | A | P | Anfangs feste Zahl von Waves mit konfigurierbaren Siegbedingungen; Endless später optional. |
| REQ-GAME-004 | A | E | Steuerbare mobile Verteidiger mit Move-Commands und automatischer Zielauswahl; kein manuelles Angriffsziel-Micro. |
| REQ-GAME-005 | A | P | Alle Ingame-Spieler besitzen zu Beginn mindestens ein HQ; Verlust aller gültigen HQs führt zur Niederlage im Standardmodus. |
| REQ-GAME-006 | A | P | Gebäude besiegter Spieler können je Rules neutral verbleiben oder verschwinden. |
| REQ-GAME-007 | A | P | Globale Pause (auch Multiplayer), UI/Netzwerk bleiben aktiv; Beschleunigung optional, nicht prioritär. |
| REQ-GAME-008 | A | E | Kein Fog of War; Teams zunächst statisch, spätere dynamische Diplomatie nicht beschlossen. |
| REQ-GAME-009 | V | P | Niederlage/Sieg durch konfigurierbare Conditions, Prüfung am definierten Tick-Ende statt festem HQ-Objekt. |

Siehe [Game Modes](gameplay/GAME_MODES.md), [Vision](VISION.md), [Workflow](development/WORKFLOW.md).

## Ziele und Wellen

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-WAVE-001 | A | P | Dedizierte Ziel-Entities getrennt von HQ; mehrere Spieler können dasselbe Ziel verteidigen. Individuelle/Team-/mehrere Ziele möglich. |
| REQ-WAVE-002 | A | P | Gegner am Ziel verursachen definierten, gegnerspezifischen Schaden und verschwinden; entkommene Gegner sind keine belohnten Kills. |
| REQ-WAVE-003 | A | P | Wave-Start nach vollständiger Erledigung der vorigen Wave. |
| REQ-WAVE-004 | A | P | Zeitbasierte Waves können überlappen. |
| REQ-WAVE-005 | A | P | Nach abgeschlossener Wave ein konfigurierbarer Vorbereitungstimer. |
| REQ-WAVE-006 | A | P | Nach abgeschlossener Wave warten, bis alle relevanten Spieler bereit sind. |
| REQ-WAVE-007 | V | E | Conditions und Wave-Sequenzen kombinierbar; unabhängige regionale Sequenzen und Statistiken je Wave. |
| REQ-WAVE-008 | A | P | Gegner verfolgen Ziele mit einfacher Logik; Fähigkeiten möglich, keine ausgefeilte Gegner-KI erforderlich. |

Siehe [Waves and Objectives](gameplay/WAVES_AND_OBJECTIVES.md).

## Karten, Bauen, Bewegung

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-MAP-001 | A | P | Eine zusammenhängende flache Karte, logische Spieler-/Team-/Bau-/Spawn-/Zielbereiche, keine Multi-World-Engine als Anforderung. |
| REQ-MAP-002 | A | P | Unabhängig konfigurierbare Begehbarkeit, Bebaubarkeit und Projektilobstruktion. |
| REQ-MAP-003 | A | P | Keine Krater, Höhenmechanik oder Terrainerschaffung als Spielmechanik; höchstens später rein visuelle 3D-Darstellung. |
| REQ-NAV-001 | A | P | Mazing und vorgegebene nicht blockierbare Pfade (Fixed Route) unterstützt. |
| REQ-NAV-002 | A | P | Bau darf keinen erforderlichen Gegnerweg vollständig versperren, auch keine bereits aktiven Gegner einschließen. |
| REQ-NAV-003 | A | P | Gegner dürfen einander überlappen; keine gegenseitige Kollisionsauflösung. |
| REQ-NAV-004 | V | F | Grid-Navigation mit kontinuierlichen Weltkoordinaten, shared Flow Fields für viele gleiche Ziele, A* für individuelle Ziele; später hierarchisch. |
| REQ-NAV-005 | V | E | Bewegungstypen, unterschiedliche Radien, Kosten/Masken; Navigation und Kollisionsmodell getrennt von Zeichnung. |
| REQ-BUILD-001 | A | P | Gebäude individuell mit Placement Grid (z. B. 1/32/64); Footprint unabhängig, belegte Navigationsfelder berechnen. |
| REQ-BUILD-002 | A | P | Bauen in Waves grundsätzlich möglich; Phase als konfigurierbare Bauvoraussetzung (während, zwischen, beide). |
| REQ-BUILD-003 | A | P | Baugebiete, Regionsbeschränkung und Nähe zu HQ/anderen Gebäuden als konfigurierbare Möglichkeiten; erweiterbare Build Area Providers. |
| REQ-BUILD-004 | A | P | Verkaufbarkeit und prozentuale Erstattung als Definitionseigenschaften; Gebäude verschenken möglich (Transfermechanik ggf. später). |
| REQ-BUILD-005 | A | P | Sofortplatzierung oder Vorproduktion mit definierter Dauer; keine Baustellen auf Karte im ersten Umfang. |
| REQ-BUILD-006 | A | P | Je Produktionsanlage zunächst ein aktiver Auftrag, Queue für mehrere nacheinander. |
| REQ-BUILD-007 | A | P | Fertige Gebäude lagerbar, Lagerkapazität konfigurierbar; Produktion und Platzierung unabhängig. |
| REQ-BUILD-008 | V | P | Einheitliche Validierung für Bauvorschau und Command; Vorschau nicht autoritativ; voll belegtes Lager hält fertigen Auftrag zurück. |
| REQ-BUILD-009 | V | P | Vorläufig Vollkosten beim Einreihen; Abbruch/Rückerstattung und Besitzwechsel/Verlust einer Produktion offen. |
| REQ-BUILD-010 | V | E | Juggling zunächst zulassen, später anhand Tests ggf. begrenzen. Nicht ausnutzbares Pathing ist kein belegtes Ergebnis. |

Siehe [Navigation](architecture/NAVIGATION.md), [Construction](gameplay/CONSTRUCTION.md).

## Kampf, Technologien, Wirtschaft, Handel

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-COMBAT-001 | A | P | Waffen sind separate Child-Entities, mehrere Waffen je Turm möglich; individuelle Reichweite, Cooldown/Feuerrate, Angriffseigenschaften. |
| REQ-COMBAT-002 | A | P | Geschosse als Entities, eigenständig nach Abschuss; Wände können Geschosse blockieren. |
| REQ-COMBAT-003 | A | P | Kein Friendly Fire; Schadensberechtigung und physische Geschossobstruktion unabhängig. |
| REQ-COMBAT-004 | A | P/E | Komplexes Schadensmodell mit frei definierbaren Schadensarten, Resistenzen, Schilden etc. |
| REQ-COMBAT-005 | A | P | Wählbare, freischaltbare Zielprioritäten pro Turm/Waffe; First, Last, Strong, Weak, Close usw. als Vorschläge. |
| REQ-COMBAT-006 | V | E | Pipeline über Damage Request/Modifier/Absorption/HP/Event, verschiedene Projektilmechanismen und Ziel-/Kollisionsmasken. |
| REQ-BUFF-001 | A | P | Buffs können an Spieler, Gebäude, Waffe oder andere Entity gebunden sein; temporär/permanent, gewähren Fähigkeiten und verändern Werte. |
| REQ-BUFF-002 | A | P | Auren mit Ziel-/Radiusfilter, z. B. Gegner verlangsamen oder Verbündeten Fähigkeiten geben. |
| REQ-BUFF-003 | V | P | Effektive Werte aus Basiswert + nachvollziehbaren Modifikatoren; Stacking/Order/Schranken konfigurierbar und deterministisch. |
| REQ-FACTION-001 | A | P/E | Fraktionswahl initial; Fraktionen können fundamental verschiedene Ressourcen, HQ, Fähigkeiten und Mechaniken haben. |
| REQ-FACTION-002 | A | E | Hybride Fraktionen explizit durch Übertragung fremder Gebäude/HQs; kein willkürlicher Fraktionswechsel, Original-HQ kann abgegeben werden, solange anderes vorhanden. |
| REQ-TECH-001 | A | E | Technologien/Buffs auf globaler, Team-, Spieler-, Gebäude-/Waffenebene; lokal, temporär, permanent oder besitzabhängig möglich. |
| REQ-ECO-001 | A | P | Gold universell im Standardspiel; Gegner-Kills geben konfigurierbare Goldbelohnung; Gold technisch reguläre Rules-Ressource. |
| REQ-ECO-002 | A | P/E | Belohnungsverteilung als Spieloption: mindestens Last Hit und gleichmäßige Team-Aufteilung; weitere Varianten später möglich. |
| REQ-ECO-003 | A | P | Fraktionsabhängige weitere Ressourcentypen, z. B. Energie über Generatoren. |
| REQ-ECO-004 | A | P | Ressource hat aktuellen Betrag, optional begrenzte Kapazität und Produktions-/Verbrauchsfluss. |
| REQ-ECO-005 | A | P | Diskrete Kosten vollständig bezahlbar, bevor Auftrag angenommen wird; laufende Kosten (z. B. Schild 100 Energie/s) ebenfalls möglich. |
| REQ-ECO-006 | O | P | Unterversorgungsverhalten (Abschaltung, Skalierung, Priorität, individuell) während Wirtschaftsimplementierung klären. |
| REQ-TRADE-001 | A | E | Ressourcen-, Gebäude-/Einheitentransfer zwischen Spielern; Besitzwechsel soll Mechanik/Technologien nutzbar machen. |
| REQ-TRADE-002 | V | L | Gegenseitige Handelsangebote mit Zustimmung und atomarem All-or-nothing-Transfer, bei Annahme revalidieren. |
| REQ-TRADE-003 | X | L | Handel mit Technologie/Fähigkeiten und längerfristigen Ressourcenfluss-Verträgen. |

Siehe [Combat](gameplay/COMBAT.md), [Economy](gameplay/ECONOMY.md), [Factions](gameplay/FACTIONS.md), [Technologies](gameplay/TECHNOLOGIES.md), [Trading](gameplay/TRADING.md).

## Simulation, ECS, Commands

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-ECS-001 | A | F | ECS für spielmechanisch eigenständige Objekte auch ohne Position/Rendering: Spieler/Teams, Ziele, Gebäude, Waffen, Geschosse, Buffs etc. |
| REQ-ECS-002 | A | F | Parent optional und strukturell (Waffe ohne Turm i.d.R. sinnlos); Ownership, Team und Quellen getrennt. |
| REQ-ECS-003 | V | F | Stabile IDs, eindeutige Referenzen/Löschregeln, ggf. abgeleiteter effektiver Owner; keine Zyklen in Parent. |
| REQ-ECS-004 | A | F | Terrainfelder/Grafikpartikel und andere Massendaten nicht zwingend einzelne ECS-Entities; kompakte Daten. |
| REQ-ECS-005 | A | F | T02 vergleicht Arch 3.2.0, Friflo 3.6.0, Flecs.NET 4.0.3 und einfache Eigenlösung; Arch wurde vom Nutzer als Basis bestätigt; weitere Integrationsprüfungen offen. |
| REQ-SIM-001 | A | F | Deterministische Simulation mit initialem Seed: gleicher Ausgangszustand, gleiche Regeln/Mods/Commands/Engine ergibt gleichen State. |
| REQ-SIM-002 | V | F | Feste Schrittweite, 30 TPS als Startkandidat; zentral definierte System- und Command-Reihenfolge. |
| REQ-SIM-003 | V | F | Integer/Fixed-Point-Mathematik, bewusste Rundungs-/Überlaufregeln; kein framerateabhängiger Simulationsstate. |
| REQ-SIM-004 | V | F | Reproduzierbarer RNG und getrennte persistierbare Streams, deterministische Iteration und Tie-Breaks, kontrollierte Parallelisierung. |
| REQ-SIM-005 | A | F | Headless-fähiger, unabhängig vom Renderer testbarer Simulationskern. |
| REQ-SIM-006 | V | F | Kanonisches State Hashing und Desync-Diagnose bis auf Entity/Komponentenebene. |
| REQ-CMD-001 | A | F | Spieleraktionen als validierte Commands zentral verarbeiten und speichern/verteilen. |
| REQ-CMD-002 | V | F | Ability, Condition, Effect, Modifier und Ereignisse als kompositionale Mechanismen; Kosten/Effekte atomar validieren. |
| REQ-CMD-003 | A | F/E | Gameplay-Permission unabhängig von Ownership: eigene, Team-, feindliche oder allgemein erlaubte Aktionen und automatische Ausführung. |
| REQ-CMD-004 | V | F | Session-Berechtigung (Controller → Player) von Ability-Permission und Kostenträger trennen. |

Siehe [ECS](architecture/ECS.md), [Determinismus](architecture/DETERMINISM.md), [Commands](architecture/COMMANDS_AND_ABILITIES.md), [Domain Model](architecture/DOMAIN_MODEL.md).

## Rules, Semantik und Modding

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-RULE-001 | A | F | Vollständige Standard-Rules ohne externe Datei nutzbar, jederzeit menschenlesbar exportierbar. |
| REQ-RULE-002 | A | F | Alternative vollständige Rules und mehrere geordnete Teilpatches laden; Merge + Validierung + effective Rules. |
| REQ-RULE-003 | V | F | Eingebettete JSON-Ressourcen, Registry, schemaVersion, JSON-Schema, IDs mit Namespace, deterministische Merge-/Lösch-/Array-Konventionen. |
| REQ-RULE-004 | V | F | Statische Definitionen und Laufzeitstate getrennt, kanonischer Hash des effektiven Rulesets. |
| REQ-RULE-005 | A | L | Rules-Editor als spätere Funktion, Karten/Szenarioeditor als Chance. |
| REQ-SEM-001 | A | F | Frei definierbare Tags für semantische Gruppen, nicht Ersatz für Komponenten. |
| REQ-SEM-002 | A | F | Capabilities, Requirements und Kompatibilitätsprofile getrennt: technische Fehler sperren, Gameplay-Konflikte ggf. Warnung/Sperre, ungetestete Balance nicht automatisch sperren. |
| REQ-SEM-003 | V | E | Kuratierte Szenarien: Karte, erlaubte Fraktionen, Modus, Wellen, Rules/Patches, Empfehlungen/Spieleranzahl. |
| REQ-MOD-001 | A | E | Data Mods via Rules; C#-Code-Mods mit registrierbaren Komponenten, Systemen, Effects, Commands, Conditions, Spielmodi. |
| REQ-MOD-002 | A | L | Harmony/tiefgreifende Engine-Patches optional; kein Kompatibilitäts-/Determinismusversprechen für beliebige Mods. |
| REQ-MOD-003 | V | E | Mod-Manifest (ID, Version, Abhängigkeiten, Prüfsummen, Engine-Kompatibilität); Simulations-/visuelle Mods trennen. |
| REQ-MOD-004 | A | E | Untrusted ausführbare Mods nie automatisch bei Lobbybeitritt ausführen; Vertrauensmodell. Offizielle Erweiterbarkeit RTS/TD, keine All-Genre-Garantie. |

Siehe [Rules](architecture/RULES.md), [Metadaten](architecture/SEMANTIC_METADATA.md), [Kompatibilität](architecture/CONTENT_COMPATIBILITY.md), [Modding](architecture/MODDING.md).

## Netzwerk und Persistenz

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-NET-001 | A | E | LAN und Internet Multiplayer, Offline weiterhin möglich. |
| REQ-NET-002 | V | F/E | Serverkoordinierter deterministischer Lockstep mit geordneten Command Batches, Hashvergleich und Snapshots. |
| REQ-NET-003 | A | F/E | Mehrere Menschen steuern denselben Ingame-Spieler; vorerst identische Rechte. |
| REQ-NET-004 | A | E | Pause global synchronisiert; neue Lobby nach Laden, vorhandene Spieler durch beliebige Teilnehmer neu besetzbar. |
| REQ-NET-005 | V | E | Headless Session Host / Dedicated Server architektonisch möglich, einfache Umsetzung für Tests, keine frühe öffentliche Serverinfrastruktur. |
| REQ-NET-006 | V | L | Reconnect/Resync und später Live Join in Progress oder Spectator auf Snapshot/Replay-Basis. |
| REQ-SAVE-001 | A | F | Vollständige fortsetzbare Snapshots aus Simulationsstate, effective Rules, Modmanifest, Tick, RNG etc.; auch Netzwerkpartien. |
| REQ-SAVE-002 | A | F | Replays mit Initialzustand/Seed, Rules, Modmanifest, zeitlich geordneten Commands. |
| REQ-SAVE-003 | A | F | Menschenlesbare interoperable Dateien; aus Snapshot oder Replay gleiche Rules für neues Spiel extrahieren. |
| REQ-SAVE-004 | V | F | Format-/Engine-Versionen, Hashes, Validierung; optionale JSON-Containerkompression; Checkpoints. |
| REQ-SAVE-005 | V | E | Frühe Versionen keine versionsübergreifende Garantie, später gezielte Save-Migrationen, Replays passende Simulationsversion. |
| REQ-SAVE-006 | V | L | Replay Takeover, Seek, Branching, Beobachtung und Replays als Testfixtures. |

Siehe [Multiplayer](architecture/MULTIPLAYER.md), [Persistence](architecture/PERSISTENCE.md).

## UI, Grafik, Analyse und Automatisierung

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-UI-001 | A | P | RTS-artige Auswahl/Kontextsteuerung, Mausradzoom, Mehrfachauswahl mit Prioritäten/Gruppen. |
| REQ-UI-002 | A | P | Dynamisches Command Panel, stabile Slots/Gruppen, Aktionen verschieben sich nicht ständig bei Nichtverfügbarkeit. |
| REQ-UI-003 | V | E | Semantische gemeinsame Aktions-ID und kompatible Parameter bei heterogener Mehrfachauswahl; Hotkeys/Steuerungsgruppen. |
| REQ-UI-004 | A | P | Dynamische Ressourcenleiste, detaillierte Tooltips und Entity Inspector für Komponenten, Werte, Buffs, Beziehungen und Verfügbarkeit. |
| REQ-STAT-001 | A | P | Entity-/Waffen-/Spieler-/Team-/Wave-Statistiken: Schaden, Last Hits, erwirtschaftete Ressourcen etc.; Support-Beitrag sinnvoll abbilden. |
| REQ-STAT-002 | V | E | Eventbasierte Statistik, spielrelevante deterministische Werte vs. Analytics; Herkunft der Modifikatoren nachvollziehbar. |
| REQ-STAT-003 | V | L | Sandbox und automatisierte Balance-Versuchsreihen, Diagramme, Profiler, Debug Overlays. |
| REQ-GFX-001 | A | P | Einfache 2D-/Bitmap-Darstellung zuerst; später 3D als Option, Rendering austauschbar. |
| REQ-GFX-002 | A | P | Strategic Zoom bis gesamte endliche Karte; Darstellungs-LOD und strategische Symbole später, Performance unabhängig von Simulation. |
| REQ-GFX-003 | X | L | Eindrückliche Explosionen mit Partikeln, Noise/Shadern, optional lokaler GPU-Fluid-Simulation (2D, ggf. später volumetrisch), rein visuell. |
| REQ-AUTO-001 | A | E | Wiederholbare Aufträge und automatisches Auslösen von Fähigkeiten. |
| REQ-AUTO-002 | A | E/L | Konfigurierbare Auslöser, Conditions und Regeln verknüpfen Produktion, Bewegung, Bauen, Ressourcen und Fähigkeiten. |
| REQ-AUTO-003 | V | E | Automatisierung läuft deterministisch im Kern mit regulärer Command-Validierung, Budgets, gespeichertem Zustand, eindeutiger Reihenfolge und Debugging. |
| REQ-AUTO-004 | X | L | Autonome Verteidigungsfabriken; visueller Logikeditor, Sensoren/Speicher/Signale, physische Logikgebäude, Ingame-Skriptsprache und exportierbare Blueprints. Kein Turing-Vollständigkeitszwang. |

Siehe [UI-Steuerung](ui/CONTROLS.md), [Command Panel](ui/COMMAND_PANEL.md), [Entity Inspector](ui/ENTITY_INSPECTOR.md), [Statistiken](ui/STATISTICS.md), [Rendering](architecture/RENDERING.md), [Automatisierung](gameplay/AUTOMATION.md).

## Skalierung, Tests

| ID | Status | Priorität | Anforderung |
|---|---|---|---|
| REQ-PERF-001 | Z | F/E | 4096 × 4096 Navigationsfelder, 10.000 gleichzeitig aktive Gegner, 8 menschliche Teilnehmer; Diskussions- und Benchmarkziele, keine festen Obergrenzen. |
| REQ-PERF-002 | V | F/E | Kompakte Karten, Chunks, räumliche Indizes, shared/hierarchische Pfade, Culling/LOD; geeignete Strategien mit Messungen auswählen. |
| REQ-TEST-001 | A | F | Automatisierte Unit-/Integrations-/Determinismus-/Performance-Tests, Nutzer-Praxistests, reproduzierbarer Build mit einfachen Start/Test-Skripten. |
| REQ-TEST-002 | V | F | Save/Load/Replay/Lockstep Hash-Tests und reproduzierbare Benchmarkfälle mit protokollierter Umgebung. |

Siehe [Performance](development/PERFORMANCE_TARGETS.md), [Tests](development/TESTING.md).

Technische Umsetzungszuordnung aller 119 IDs: [Spezifikation / Traceability](specification/05_TRACEABILITY.md). Keine Gameplayanforderung ist bereits implementiert.

Teilnachweis v0.1.0: F01–F06, insbesondere REQ-SIM-003/004 (numerischer Kern), PROJ-002/005 und TEST-001 (Build/Tests) sowie SIM-002/005 (Tickwerttyp/headless Core, noch keine Simulationspipeline). Konzeptstatus und Prioritäten bleiben unverändert. [Implementierungsbericht](development/implementation/PHASE_011_FOUNDATION.md).

Teilnachweis v0.1.1: F07–F11, REQ-ECS-001–003/005, SIM-004/005; Nutzer bestätigte Windows-Smoke. Teilnachweis v0.1.2: F12–F16, REQ-SIM-001–006, CMD-001/003/004 (kleiner interner Sample-Command, noch keine Session-/Produktionsrechte), GFX-002 (immutable Read Model, noch kein Rendering), TEST-001. [01.3](development/implementation/PHASE_013_SIMULATION.md). Keine Änderung der Konzeptstatus/IDs/Prioritäten.

02.1: REQ-RULE-001–004 teilweise produktiv nachgewiesen (kleiner Definitionstypumfang, kein komplettes Gameplay/Editor/Mods); REQ-ECS-001–005 und REQ-SIM-001–006 erweitert um Rules-Bootstrap/Identity. Alle Anforderungs-IDs, Konzeptstatus und Prioritäten unverändert. [Nachweise](development/implementation/PHASE_021_RULES.md).

02.2: REQ-CMD-001–004, REQ-NET-003 und REQ-ECO-003–005 teilweise produktiv geprüft anhand lokaler Session-/Deploy-/Wallet-Fixture; keine endgültige Ökonomie, Fähigkeiten, Multiplayerprotokolle oder Save/Replay. [02.2](development/implementation/PHASE_022_SESSION.md). Alle 119 Konzept-IDs, Status/Prioritäten unverändert.

02.3: REQ-SAVE-001/003/004 teilweise produktiv geprüft (vollständiger derzeitiger State, embedded Rules, leerer Modmanifest, lesbares v1 JSON, Hashprüfung/Rules-Extraktion; Replay/Netzwerk/echte Mods/Migration/Kompression ausstehend). REQ-NET-004 teilweise lokal bei Restore neue Teilnehmerzuordnung. Alle 119 Konzept-IDs, Status/Prioritäten unverändert. [02.3](development/implementation/PHASE_023_SNAPSHOT.md).

02.4: REQ-SAVE-002/003/004 teilweise produktiv geprüft (vollständige Replay-Datei ab Snapshot mit wirksamen Rules, leerem Modmanifest, kanonischen Batches, Hashkette, Rules-Extraktion; Replay-Viewer/Seek/Migration/Echtmods offen). REQ-TEST-002 durch frische Prozesse/Oracle erweitert. Alle 119 Konzept-IDs, Status/Prioritäten unverändert. [02.4](development/implementation/PHASE_024_REPLAY.md).

03.1 Teilnachweis: REQ-GFX-001/002 (Godot primitive Darstellung echter ECS-Frames, Strategic Zoom/Pan/LOD), REQ-UI-001/004 (single ID pick/kurze read-only Anzeige), REQ-SIM-005/006/TEST-001/002 (Headless/Client Hashkette). Echte Spiellast, volle UI/Inspector, Karte, Windows-GUI und GPU offen. Alle IDs/Status/Prioritäten unverändert. [03.1](development/implementation/PHASE_031_CLIENT.md).
