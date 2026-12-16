# Glossar

| Begriff | Bedeutung |
|---|---|
| Entity | Stabile Identität im ECS, mit Komponenten; kann unsichtbar und positionslos sein. |
| ECS | Entity Component System: Entities, Datenkomponenten, Systeme mit Verhalten. |
| Parent | Strukturelle Abhängigkeit (z. B. Waffe → Turm), nicht Besitz. |
| Owner | Spielmechanischer Besitzer, unabhängig von Parent. |
| Participant / Controller | Menschlicher Teilnehmer bzw. Eingabeinstanz einer Sitzung. |
| Player | Ingame-Akteur mit State, Ressourcen, HQs und ggf. Team; mehrere Participants möglich. |
| Team | Spielmechanische Kooperation/Zugehörigkeit. |
| HQ | Hauptgebäude; Verlust aller gültigen HQs führt im Standardmodus zur Niederlage. |
| Goal | Separates Verteidigungsziel, das bei Gegnerankunft Schaden erhält. |
| Wave / Wave Sequence | Einzelne Gegnerwelle bzw. Zeitfolge von Wellen; können überlappen. |
| Kill / Despawn | Getötet (kann Loot auslösen) vs. ohne Kill entfernt (z. B. Ziel erreicht). |
| Mazing | Gegner navigieren um errichtete Hindernisse; vollständiges Blockieren unzulässig. |
| Fixed Route | Vorgegebener, nicht blockierbarer Gegnerpfad. |
| Placement Grid | Raster des Bauankers pro Definition; unabhängig von Footprint und Navigation. |
| Footprint | Physische/belegte Fläche eines Objekts; ggf. mehrere Kollisionsbedeutungen. |
| Navigation Grid | Diskretisierung für Pfadsuche, nicht Darstellung oder Placement Grid. |
| Flow Field | Zielbezogenes Distanz-/Richtungsfeld zur gemeinsamen Navigation vieler Gegner. |
| Spatial Index | Räumlicher Index für effiziente Bereichs-, Kollisions- und Zielabfragen. |
| Definition / Rules | Statische, datengetriebene Konfiguration; Effective Rules = validierte gemergte Fassung. |
| Rules Patch | Geordnete Teiländerung einer Rules-Datei. |
| Command | Angeforderte Handlung mit Akteur, Tick, Parametern; wird validiert. |
| Ability | Verfügbare Fähigkeit, definiert Kosten, Voraussetzungen, Berechtigungen, Effekte. |
| Condition / Permission | Voraussetzung bzw. Gameplay-Berechtigung einer Handlung. |
| Effect / Modifier | Zustandsänderung bzw. Beitrag zu einem berechneten Wert. |
| Buff / Aura | Zeitlich oder permanent wirksamer Effekt; Aura beeinflusst gefilterte Ziele räumlich. |
| Tag / Capability | Bedeutungskategorie vs. tatsächliche technische Fähigkeit. |
| Presentation Metadata | Gruppierung, Slots, Sichtbarkeit, Icons und semantische UI-Aktions-ID. |
| Tick / TPS | Diskreter Simulationsschritt / Schritte pro Spielsekunde. FPS sind Renderfrequenz. |
| Determinismus | Gleiche Simulationsversion, Regeln, Mods, Eingaben und initialer Zustand ergeben gleichen State. |
| RNG | Reproduzierbarer Zufallszahlengenerator, State muss persistierbar sein. |
| State Hash / Desync | Kanonischer Zustandsfingerabdruck / divergender State bei gleichem Tick. |
| Snapshot | Vollständiger fortsetzbarer Simulationszustand (nicht Bild-Screenshot). |
| Replay | Reproduzierbarer Ausgangszustand mit geordnetem Command Log, optional Checkpoints. |
| Lockstep | Alle Teilnehmer simulieren autoritativ koordinierte geordnete Command-Batches. |
| Headless | Ausführung ohne Grafik/Audio. |
| Auto-Cast | Automatische Auslösung einer Ability bei erfüllten Bedingungen. |
| Blueprint | Perspektivisch exportierbare Vorlage für eine Verteidigungs-/Automatisierungsstrategie. |
| ADR | Architecture Decision Record: nachvollziehbarer technischer Beschluss. |
| Vertical Slice | Kleine durchgängige spielbare Referenz, nicht umfassende Engine. |
