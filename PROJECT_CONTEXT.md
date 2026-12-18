# Projektkontext – Einstieg für kommende Iterationen

**Supreme Defense 2 · v0.0.1 · Phase 00.3.1 · 18.12.2026**

## Auftrag

Der Projektinhaber möchte SD2 als langfristiges gemeinsames Projekt entwickeln; die vollständige Implementierung liegt bei der KI, praktische Spieltests und Richtungsentscheidungen erfolgen gemeinsam. Nach jeder abgeschlossenen Iteration wird ein vollständiges Repository mit Dokumentation bereitgestellt. Dieses Repository ersetzt die Abhängigkeit von einem langen Chat. Es ist nicht erforderlich, den gesamten ursprünglichen Dialog zu rekonstruieren.

## Kernvision

Offene Tower-Defense-Plattform mit RTS-artigem technischen Fundament, sehr unterschiedlichen Fraktionen, flexiblen Rules, deterministischer Simulation, LAN/Internet-Koop, Replays und Snapshots. Die strategische Tiefe soll aus Verteidigung, Wirtschaft, Fähigkeiten, Technologien, Analyse und optionaler Automatisierung statt hektischem Micromanagement stammen. PvE ist Hauptmodus; Tower War ein späterer PvP-Modus (Gegner versenden, kein allgemeines RTS-PvP). Mobile Einheiten sind erlaubt, greifen automatisch an. Kein Fog of War. Einsteiger dürfen einfach spielen; Experten sollen tief optimieren können.

## Wichtige abgestimmte Eckpunkte

- ECS für spielmechanische Entities: Spieler, Teams, Gebäude, Waffen, Geschosse, Buffs, Ziele, Wellen, etc. Parent = strukturelle Abhängigkeit; Besitz unabhängig. Geschosse existieren eigenständig; Waffen sind Bestandteile eines Turms. Terrain/Navigation als kompakte Massendaten statt Entity pro Feld.
- Determinismus mit initialem Seed und aufgezeichneten Commands. Standalone-C#-Simulation, headless; Godot als austauschbare Darstellung vorgesehen. Fixed Tick, Fixed-Point, Hashing, serverkoordinierter Lockstep sind konzeptionelle technische Kandidaten, zu evaluieren.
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

4096 × 4096 Navigationsfelder (16.777.216), 10.000 gleichzeitig aktive Gegner, 8 menschliche Teilnehmer; 30 TPS vorgeschlagen. Zusätzliche Entities und Lastprofile beachten. Hardware-/Latenz-/Speicherbudgets und konkrete Bibliotheken nicht festgelegt. Siehe [Performance](docs/development/PERFORMANCE_TARGETS.md).

## Nächster Schritt

Phase 00.3.1 (T01/T02) untersucht, Empfehlung noch keine endgültige Produktionsentscheidung: .NET 10 LTS/C# 14, SDK 10.0.405, Godot 4.8 .NET, Arch 3.2.0. Linux-Headless-CLI und Godot teilen unabhängige Library samt Arch und eingebettetem JSON; gleicher Hash. 4 ECS-Kandidaten mit 17.509 Entities, Save-DTO-Roundtrip und gleicher kanonischer Hash geprüft; rohe Query-Reihenfolge bei unterschiedlichem Insert unterschiedlich. Arch und Flecs können neue DLL-Komponente vor/nach World-Initialisierung aufnehmen; Friflo nur vorher im Test. Stabile Spiel-IDs, SD2-Typ-ID/Codec-Registry und deterministische Side-Effect-Commits unabhängig vom ECS. Keine Hot-Reload-Pflicht, Modset zu Matchstart fixieren. Ergebnisse und offene Gates: [T01](docs/development/evaluation/T01_RUNTIME_AND_GODOT.md), [T02](docs/development/evaluation/T02_ECS.md).

Nächste Teiliteration T03 (deterministische Mathematik/State Hash/Scheduling) und T04 (Navigation/Spatial Index), T05–T09 danach; Nutzerfeedback zu Runtime/ECS, Windows-Validierung und konkrete Produktentscheidungen ausstehend. Kein Produktionsspielcode, nur ausführbare Experimente. [Evaluierungsplan](docs/development/TECHNICAL_EVALUATION.md).

## Orientierung im Repository

1. [Anforderungen](docs/REQUIREMENTS.md): Status und IDs; Details in Fachdateien.
2. [Entscheidungen](docs/DECISION_LOG.md): Begründungen und ersetzte Vorstellungen.
3. [Offene Fragen](docs/OPEN_QUESTIONS.md): Nicht versehentlich als gelöst behandeln.
4. [Roadmap](docs/ROADMAP.md): Meilensteine und First Playable.
5. [Architektur](docs/architecture/OVERVIEW.md): Modulgrenzen und Domänenmodell.
6. [Workflow](docs/development/WORKFLOW.md), [Tests](docs/development/TESTING.md), [Risiken](docs/RISKS.md).
7. [Prototypreferenz](docs/development/LEGACY_PROTOTYPE.md): Nur historische statische Sichtung; kein Port und kein Build.

## Verlässlichkeit

Die Dokumentation konsolidiert den bisher sichtbaren Projektverlauf, keine wortgetreue Chatabschrift. Der Nutzer stimmte der Konzeption in den nicht gesondert kommentierten Punkten zu; technische Kandidaten, hypothetische Beispiele, Zahlen, experimentelle Optionen und ausdrücklich offene Details wurden dennoch nicht als endgültig festgelegt. Ursprüngliches C++-ZIP nicht erneut geprüft. In v0.0.1 wurden T01/T02 anhand offizieller Dokumentation und ausgeführter Spikes untersucht; Ergebnisse gelten nur für geprüfte Konfiguration und begrenzte Last. Windows-Run/Export, vollständiger Determinismus und reale Spiel-/Kartenlast nicht nachgewiesen. Künftige explizite Nutzerbeschlüsse sind maßgeblich; bei widersprüchlichen Dokumenten zuerst klären, dann konsistent aktualisieren.
