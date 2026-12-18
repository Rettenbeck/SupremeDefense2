# Projektkontext – Einstieg für kommende Iterationen

**Supreme Defense 2 · v0.0.2 · Phase 00.3.2 · 18.12.2026**

## Auftrag

Der Projektinhaber möchte SD2 als langfristiges gemeinsames Projekt entwickeln; die vollständige Implementierung liegt bei der KI, praktische Spieltests und Richtungsentscheidungen erfolgen gemeinsam. Nach jeder abgeschlossenen Iteration wird ein vollständiges Repository mit Dokumentation bereitgestellt. Dieses Repository ersetzt die Abhängigkeit von einem langen Chat. Es ist nicht erforderlich, den gesamten ursprünglichen Dialog zu rekonstruieren.

## Kernvision

Offene Tower-Defense-Plattform mit RTS-artigem technischen Fundament, sehr unterschiedlichen Fraktionen, flexiblen Rules, deterministischer Simulation, LAN/Internet-Koop, Replays und Snapshots. Die strategische Tiefe soll aus Verteidigung, Wirtschaft, Fähigkeiten, Technologien, Analyse und optionaler Automatisierung statt hektischem Micromanagement stammen. PvE ist Hauptmodus; Tower War ein späterer PvP-Modus (Gegner versenden, kein allgemeines RTS-PvP). Mobile Einheiten sind erlaubt, greifen automatisch an. Kein Fog of War. Einsteiger dürfen einfach spielen; Experten sollen tief optimieren können.

## Wichtige abgestimmte Eckpunkte

- ECS für spielmechanische Entities: Spieler, Teams, Gebäude, Waffen, Geschosse, Buffs, Ziele, Wellen, etc. Parent = strukturelle Abhängigkeit; Besitz unabhängig. Geschosse existieren eigenständig; Waffen sind Bestandteile eines Turms. Terrain/Navigation als kompakte Massendaten statt Entity pro Feld.
- Determinismus mit initialem Seed und aufgezeichneten Commands. Standalone-C#-Simulation, headless; Godot als austauschbare Darstellung vorgesehen. Fixed Tick, Fixed-Point, Hashing sind mit T03 untersucht (Vorschläge, nicht eingefroren), serverkoordinierter Lockstep in T06 zu evaluieren.
- Eine flache Karte, keine parallelen Worlds, keine Krater oder Terrainneuschaffung. Mazing und unblockierbare Fixed Routes; Baustopp bei vollständiger Blockade sowohl von Spawn als auch aktiven Gegnern. Überlappende Gegner. Individuelles Placement Grid je Gebäude, Footprint und Navigation getrennt. Bauflächen, HQ-Radius und erweiterbare Bauzonen als mögliche Rules-Constraints.
- Hauptgebäude als Existenzgrundlage: ohne gültiges HQ verliert Spieler; eigener oder gemeinsamer dedizierter Gegnerziel-Entity getrennt vom HQ. Gegner am Ziel verursachen individuellen Schaden und despawnen; keine Kill-Belohnung für entkommene Gegner. Feste Zahl Waves zuerst, Endless später optional. Vier konfigurierbare Wave-Startmodi (vollständig erledigt, zeitbasiert auch überlappend, Pause nach Ende, alle bereit).
- Bauen während Waves grundsätzlich erlaubt; Phase als Ability/Build-Condition. Ein aktiver Produktionsauftrag pro Anlage, Queue und Lagerkapazität fertiger Gebäude. Sofortige und zeitbasierte Vorproduktion, Karteneinheit erscheint erst bei Platzierung; zunächst keine RTS-Baustellen.
- Gold universell im Standardspiel, Kill-Belohnung; Verteilung konfigurierbar z.B. Last Hit oder Team Split (Snowballing vermeiden). Andere Ressourcen fraktionsabhängig; diskrete Vollkosten, Mengen, Flussraten, optionale Kapazitäten und laufende Kosten. Verschenken von Gebäuden; Verkauf pro Definition mit Rückerstattungswert. Hybride Fraktionen durch HQ-/Gebäudeübernahme ausdrücklich erwünscht.
- Separate Waffen-Entities, individuelle Reichweiten/Feuerrate/Prioritäten, mehrere Waffen pro Turm, Geschosse mit Hindernissen, kein Friendly Fire. Mehrere Schadensarten, Resistenzen, Schilde, Auren, Upgrades/Forschung global/team/spieler/lokal, Buffs gewähren Fähigkeiten. Zielprioritäten freischaltbar; keine manuelle Auswahl einzelner anzugreifender Gegner.
- Commands/Abilities/Conditions/Effects/Modifiers; Berechtigungen können Besitzer, Team, Gegner, beliebige Spieler oder Simulation zulassen. Mehrere Menschen dürfen denselben Ingame-Spieler steuern, zunächst gleichberechtigt. Pause für alle; beim Laden neue Teilnehmerzuordnung, unbesetzte Spieler befüllbar. Live Join in Progress später optional. Dedicated Host als möglicher Betriebsmodus, keine frühe Serverinfrastruktur.
- Standard-Rules müssen ohne externe Datei nutzbar und exportierbar sein; eingebettetes JSON im Build als Präferenz. Menschlich lesbare vollständige Rules + geordnete Teilpatches, Schema/Validierung, stabile IDs. Snapshot mit effektivem Ruleset, Modmanifest und vollständigem State; Replay mit Startzustand/Commands, Rules, Mods, Version; interoperabler Rules-Export. Kompression optional. Alte Replays nicht pauschal versionsübergreifend garantieren.
- Tags, Capabilities, Requirements, Kompatibilitätsprofile und UI-Metadaten getrennt. Technisch ungültige Kombinationen sperren, ungetestete Balance nicht automatisch sperren. Stabile Command-Slots; verfügbare/unverfügbare Fähigkeiten verschieben Buttons nicht ständig; semantische Aktionen bei Mehrfachauswahl.
- RTS-artiges Frontend: Auswahl, Rechtsklick, Mausrad, Strategic Zoom bis gesamte Karte, einfache 2D-Grafik zuerst, 3D möglich. Detailtooltips (Basis/effektiver Wert/Herkunft), Inspector und Statistiken, inkl. Kills, Schaden, Ressourcen, Support. GPU-Partikel/Fluids rein kosmetisch, spätes Experiment.
- Automatisierung: Wiederholaufträge und Auto-Cast, langfristig Sensoren/Logik/Variablen/Ereignisse/Actions, autonome Verteidigungsfabriken und Blueprints; visuelle Programmierung, physische Logikgebäude und Skriptsprache experimentell. Kontrollierte, deterministische und budgetierte Ausführung über dieselben Commands; kein beliebiger Speicherzugriff.
- Open Source gewünscht; konkrete Lizenz offen. Windows x64 zunächst ausreichend; VS Code; Steam optional, Offline/LAN unabhängig. Data Mods, registrierbare .NET-Module, ggf. Harmony; keine automatische Ausführung untrusted DLLs.

## Ziele (vorläufig, keine Obergrenzen)

4096 × 4096 Navigationsfelder (16.777.216), 10.000 gleichzeitig aktive Gegner, 8 menschliche Teilnehmer; 30 TPS vorgeschlagen. Zusätzliche Entities und Lastprofile beachten. Hardware-/Latenz-/Speicherbudgets noch nicht festgelegt; Runtime-/ECS-Basis bestätigt (T01/T02). Siehe [Performance](docs/development/PERFORMANCE_TARGETS.md).

## Aktueller Stand und nächster Schritt

**Vom Nutzer am 18.12.2026 nach v0.0.1 bestätigt**: .NET 10 LTS/C# 14, SDK 10.0.405, Godot 4.8 .NET, Arch 3.2.0 als Basis; Windows-Run/Export und weitere Gates offen. Linux-Headless-CLI und Godot teilen unabhängige Library samt Arch und eingebettetem JSON; gleicher Hash. 4 ECS-Kandidaten mit 17.509 Entities, Save-DTO-Roundtrip und gleicher kanonischer Hash; rohe Query-Reihenfolge bei unterschiedlichem Insert unterschiedlich. Arch und Flecs können neue DLL-Komponente vor/nach World-Initialisierung aufnehmen; Friflo nur vorher im Test. Stabile Spiel-IDs, SD2-Typ-ID/Codec-Registry und deterministische Side-Effect-Commits unabhängig vom ECS. Keine Hot-Reload-Pflicht, Modset zu Matchstart fixieren. [T01](docs/development/evaluation/T01_RUNTIME_AND_GODOT.md), [T02](docs/development/evaluation/T02_ECS.md).

**Phase 00.3.2 / v0.0.2**: T03 (Fixed Tick 30 TPS Kandidat, int64 Dezimalskala 10⁶ / Int128, Rechenreste, PCG32, Hostsequenz und ID-sortierte Side Effects, kanonischer Hash). 600 Tickhashes in zwei Arch-Instanzen, Snapshot 217, vollständiges und Snapshot-Replay, zusätzlicher Prozess; gezielter Desync-Pfad. T04: Reverse BFS shared Field, orthogonale kontinuierliche Bewegung, A* Einzelziele, Fixed Route-Reservierung, Build-Transaktionen mit Spawn/aktiven Segmentendpunkten und Grid-Spatial-Queries. 4096² erzeugt und validiert, 10.000 bewegte Agents, 230 ms globaler gültiger Rebuild, 208 MiB explizite Arrays; isolierte 512² Domain ca. 1,64 ms, keine allgemeine Chunk-Lösung. Dichte Range-Abfragen ebenfalls teuer. Deterministische, budgetierte Rebuilds/dynamische oder hierarchische Wege und Combat-Profile offen, keine integrierte Produktion. Zwei ADRs als Vorschläge: [T03](docs/development/evaluation/T03_DETERMINISM.md), [T04](docs/development/evaluation/T04_NAVIGATION.md).

**Nächste Teiliteration 00.3.3**: T05 Rules/Serialisierung/Mods (eingebettete Defaults, Patches, kanonische Typ-Registry, JSON 64-bit/Fixed-Point-Kodierung, Modmanifest, Snapshot/Replay-Rules-Extraktion); T06 Netzwerk (Lockstep-Probe echte separate Prozesse, Transport/LAN, shared Controller, Pause/Snapshot/Lobby, Delay/Loss, Sicherheits-/Vertrauensgrenzen). Scope je Risiko, noch keine Produktionsengine. T07–T09 danach. Nutzerfeedback zu T03/T04 einholen; Lizenz bleibt offen. [Evaluierungsplan](docs/development/TECHNICAL_EVALUATION.md).

## Orientierung im Repository

1. [Anforderungen](docs/REQUIREMENTS.md): Status und IDs; Details in Fachdateien.
2. [Entscheidungen](docs/DECISION_LOG.md): Begründungen und ersetzte Vorstellungen.
3. [Offene Fragen](docs/OPEN_QUESTIONS.md): Nicht versehentlich als gelöst behandeln.
4. [Roadmap](docs/ROADMAP.md): Meilensteine und First Playable.
5. [Architektur](docs/architecture/OVERVIEW.md): Modulgrenzen und Domänenmodell.
6. [Workflow](docs/development/WORKFLOW.md), [Tests](docs/development/TESTING.md), [Risiken](docs/RISKS.md).
7. [Prototypreferenz](docs/development/LEGACY_PROTOTYPE.md): Nur historische statische Sichtung; kein Port und kein Build.

## Verlässlichkeit

Die Dokumentation konsolidiert den bisher sichtbaren Projektverlauf, keine wortgetreue Chatabschrift. Der Nutzer stimmte der Konzeption in den nicht gesondert kommentierten Punkten zu; technische Kandidaten, hypothetische Beispiele, Zahlen, experimentelle Optionen und ausdrücklich offene Details wurden dennoch nicht als endgültig festgelegt. Ursprüngliches C++-ZIP nicht erneut geprüft. In v0.0.1–0.0.2 wurden T01–T04 mit Quellen und ausgeführten Spikes untersucht; Ergebnisse gelten nur für geprüfte Konfiguration und begrenzte Last. Windows-Run/Export, vollständiger oder plattformübergreifender Determinismus und integrierte Spiel-/Kartenlast nicht nachgewiesen. Künftige explizite Nutzerbeschlüsse sind maßgeblich; bei widersprüchlichen Dokumenten zuerst klären, dann konsistent aktualisieren.
