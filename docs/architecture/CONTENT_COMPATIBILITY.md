# Inhaltskompatibilität und Szenarien

REQ-SEM-002–003. Offene Rules lassen Kombinationen zu, die nicht sinnvoll/balanced sein müssen. Drei Ebenen:

| Ebene | Prüfung | Ergebnis |
|---|---|---|
| Technisch | Typregistrierung, Referenzen, Engine-/Mod-Abhängigkeiten, notwendige Mechanismen | Fehler blockiert Start |
| Gameplay | Kartenfähigkeiten/-constraints vs. Fraktions-/Spielmodusanforderungen | deklarierte harte Voraussetzung blockiert, weiche Empfehlung warnt |
| Balancing | getestete/empfohlene Kombinationen, Szenario/Profile | Kennzeichnung, nicht automatisch Sperre |

Beispiel: eine Fraktion, die zwingend veränderbare Gegnerpfade braucht, passt nicht auf eine reine Fixed-Route-Map. Karte kann Capability modifiableEnemyPaths bereitstellen oder per Constraints ausschließen. Fraktion deklariert Requirement statt hartcodierter Map-ID-Liste; Capability und Constraint müssen konsistent validiert werden. Unbekannte/ungetestete Mods nicht automatisch als balanced oder inkompatibel bewerten. Balance kann nicht zuverlässig aus Tags abgeleitet werden. Spätere Balance-Lab-Tests sind Evidenz unter konkreten Szenariobedingungen, kein Universalbeweis.

Kuratierte Szenarien verknüpfen Map, Modus, erlaubte/empfohlene Fraktionen, Wave-Set, Rules-Patches, Belohnungsverteilung, Spieleranzahl, getestete Version. Freier Custom-Modus für Experimentierende, solange technische Voraussetzungen erfüllt. Lobby zeigt Fehler/Warnungen mit Begründung und betroffenen IDs; effective Rules/Map/Fraktionswahl gemeinsam prüfen vor Start.
