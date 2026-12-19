# Domänenmodell

Alle Namen sind konzeptionelle technische Kandidaten, keine API.

| Entity/Objekt | Mögliche Komponenten / State |
|---|---|
| World / Match | Tick, Startkonfiguration, Seed/RNG-Streams, Modus, Ergebnis |
| Map | Maßeinheiten, Dimension, Terrain-/Chunkdaten, Zonen, Spawns/Goals |
| Team | Zugehörigkeiten, ggf. gemeinsame Regeln/Pool |
| Player | Ressourcen/Buff-/Tech-Scope, Team, initiale Fraktion, defeated |
| Participant | Sessionidentität und Zuordnung zu Player(n), nicht identisch mit ECS-Player; Session-State getrennt |
| HQ / Gebäude | Owner, Position, Footprint, HP, Definition, optional HQ-/Production-/BuildArea-Component |
| Turm / mobile Einheit | Owner, Position, Health, Selection, Bewegung optional, Child-Waffen |
| Waffe | Parent, TargetPriority, Cooldown, effektive Werte, Target |
| Projectile | Position/Velocity, Lebenszeit, CollisionMask, Source-/Owner-Daten |
| Buff/Aura | Träger, Quelle, Dauer, Scope/Filter, Modifier/Effects |
| Gegner | NavigationProfile/FixedRoute, Goal, WaveMembership, Health, Reward |
| Goal/Spawn | Position/Region, Schutzwerte bzw. Spawnmechanik |
| Wave / Sequence | Status, Schedule, Conditions, Member-/Statistikdaten |
| Ability | Definition, Quelle, Permission, Kosten, Availability, ggf. Laufzeitstatus als Entity/Komponente |
| Production Job | Producer, Owner, Produktdefinition, bezahlte Kosten, Fortschritt, Platzierungsstatus |
| Tech / Research | Scope, Grant, Fortschritt/Dauer, Voraussetzung |
| Trade Offer | Beteiligte, Güter, Status/Frist |
| Automation | Programm/Definition, Player, Register/Timer, Pending Actions, Budget |
| Statistic | Zähler (spielrelevant oder analytisch) pro relevanter Entity/Scope |

Entities können mehrere Rollen besitzen (mobiles HQ mit Waffen/Produktion). Fähigkeiten, Buffs, Technologies müssen nicht auf Positions-Entities beschränkt sein. Definitionen unveränderlich pro Match; Runtime-Entities tragen stabilen Definition-Key plus veränderliche Komponenten. Massendaten wie Terrain, Navigation, Spatial Cache und Grafik separat. Derived State reproduzierbar neu aufbauen oder deterministisch persistieren. Netzwerkidentität, Display Name, lokal selektierte Entity, Kamera und UI niemals implizit als Gameplay-Owner/Player behandeln.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/02_SIMULATION_CONTRACT.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.
