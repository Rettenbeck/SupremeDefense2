# Steuerung und Auswahl

REQ-UI-001–003, REQ-GAME-004. RTS-artige Bedienung vorgesehen: Linksklick auswählt, Rechtsklick kontextabhängiger Befehl, Mausrad Zoom, Kamera-Pan und dynamisches Command Panel. Mobile Verteidiger bewegbar/positionierbar, greifen automatisch mit Zielpriorität an. Kein manuelles Schussziel-Micromanagement. UI-Kamera/Selection lokal, nicht Teil des Simulationsstate. Pause global, nicht nur UI. Build Preview und Reichweiten sind lesende Darstellungen.

## Mehrfachauswahl

Gewünscht: Rahmenauswahl mehrerer Entities, ohne unpraktische Mischung ungleichartiger Einheiten. Vorschlag: Selection Component/Metadata mit selectable, group (z. B. DefenseBuilding, MobileUnit), priority und ggf. Entity-Typ. Rahmen wählt geeignete höchste Priorität, z. B. mobile Einheiten vor Gebäuden; einzelne Clicks/Doppelklick gleichartige sichtbare Entities, Modifier-Taste für gemischte Auswahl, Steuerungsgruppen und Hotkeys. Eigentliche konkrete Prioritätsregeln, Auswahl fremder/neutraler Entities, Kamera-Input und Modifier Keys später klären. Auswahlrechte ≠ Ability-Permission: fremde Entity kann ggf. angesehen/ausgewählt und ihre bestimmte Fähigkeit aktiviert werden, ohne allgemeine Kontrolle.

Mehrfachauswahl ermöglicht gemeinsame Befehle (z. B. Zielpriorität für 20 Türme), ggf. semantisch kompatibel trotz unterschiedlicher Abilities. UI zeigt, wie viele Entities den Befehl unterstützen; atomare Gruppenbefehle vs. einzelne validierte Commands und Fehlermeldungen noch definieren. Command Panel siehe [COMMAND_PANEL](COMMAND_PANEL.md).
