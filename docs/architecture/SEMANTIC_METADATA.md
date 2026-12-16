# Semantische Metadaten

REQ-SEM-001–003, REQ-UI-002–003. Offene Inhalte sollen zusammenpassen ohne harte Kopplung an konkrete Definitionen. Fünf unterschiedliche Konzepte: Tags als Klassifikation, Capabilities als vorhandene Funktion, Requirements als Bedingungen, Compatibility Profiles als kuratierte Verträglichkeit, Presentation Metadata als UI-Regeln.

Beispiele: Tags core:building, core:artillery, core:mechanical, core:ground. Auren/Tech können alle mechanischen Gebäude beeinflussen; Automation kann alle beschädigten Verteidiger eines Bereichs ermitteln. Tag bedeutet semantische Absicht, erzeugt aber keine Fähigkeit: mobile Tag ohne Movement-Komponente ist nicht bewegungsfähig. Capability/Komponente muss technische Funktion belegen. Namensräume und registrierte Tag-/Capability-Definitionen erleichtern Mods, Semantik und Parameter validieren. Definitionstags vs. dynamische Tags ggf. getrennt, Änderungen gameplayrelevant serialisieren/hash-en. Tags können Selection, Filter und UI-Gruppierung unterstützen, ersetzen aber nicht Presentation-Slots.

Beispiel nicht festgelegter JSON-Syntax:
```json
{"id":"core:heavy_cannon","tags":["core:building","core:defense","core:artillery","core:mechanical"]}
```

UI-spezifische Daten: Gruppen (combat, production etc.), semantische Aktions-ID, bevorzugter Slot/sortOrder, Icon, Sichtbarkeit/Reservierung; nicht aus zufälliger ECS-Query-Reihenfolge ableiten. Mehrfachauswahl darf nur semantisch und parametrisch kompatible Actions gemeinsam anbieten. Siehe [Command Panel](../ui/COMMAND_PANEL.md) und [Content Compatibility](CONTENT_COMPATIBILITY.md).
