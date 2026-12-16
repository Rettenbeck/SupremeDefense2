# Spielmodi und Ablauf

REQ-GAME-001–009, REQ-WAVE-001–008. PvE ist Hauptmodus. Ein oder mehrere Ingame-Spieler wählen ihre Fraktion, Startposition und/oder Team. Mehrere menschliche Teilnehmer können denselben Player steuern. Initial erzeugt die Fraktionsdefinition ihr HQ und Startausstattung. Ein Match hat zunächst eine feste Anzahl Runden. Ziele/Startbedingungen/Waves/Sieg- und Niederlagenregeln werden durch Rules/Szenario definiert.

## Koop und Tower War

- Einzeln: eigener Bereich und eigenes Goal, oder gemeinsame Verteidigung mehrerer Lanes.
- Koop: ein Team verteidigt gemeinsame Ziele; unterschiedliche Ingame-Spieler können eigene Ressourcen und HQs behalten. Gemeinsames Bauen oder getrennte Zonen sind Varianten.
- Tower War: Sendebauwerk mit Ability, die gegen Kosten einen Gegner für den Zielbereich eines anderen Spielers einplant. Optional automatische Waves zusätzlich. Keine Pflicht für direkte Kämpfe von Spielerarmeen; mobile Verteidiger sollen Ziele automatisch bekämpfen.
- Kein Fog of War. Teams zunächst nicht dynamisch. Keine komplexe Gegner-KI oder direktes manuelles Targeting.

## Sieg/Niederlage

Normale Spieler verlieren, wenn sie kein gültiges HQ mehr besitzen; mehrere oder fremde HQs sind möglich. Eine vorgeschlagene Prüfung am definierten Tick-Ende vermeidet transiente falsche Niederlagen bei atomaren Transfers. Eigene oder gemeinsame Goal-Entities können ebenfalls zerstört werden; der Modus definiert die Folgen (Team-/Player-Loss etc.), nicht jedes Goal ist HQ. Ein Spieler kann sein ursprüngliches HQ verlieren/verschenken, sofern ein anderes bleibt. Keine automatische Löschkaskade für alle besessenen Entities. Rules-Optionen: Gebäude bei Niederlage neutral stehen lassen oder entfernen. Umgang mit Ressourcen, bereits fliegenden Geschossen, Teilnehmern besiegter Spieler und Gleichstand offen.

## Zeit

Pause synchronisiert alle, lokale UI/Netzwerk bleiben aktiv. Bei 30 TPS (Vorschlag) beschleunigt 2× auf 60 Ticks pro realer Sekunde, nicht durch Änderung der simulierten Delta-Zeit. Wer pausieren/fortsetzen darf, ob Commands während Pause angenommen und wie Speed in Multiplayer koordiniert werden, noch offen. Vorspulen keine Priorität. Endless möglich, aber nicht First Playable.
