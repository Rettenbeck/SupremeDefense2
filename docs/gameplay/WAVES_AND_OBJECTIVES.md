# Ziele und Gegnerwellen

REQ-WAVE-001–008. Goal ist eine eigenständige Entity mit möglichen Komponenten für HP, Schilde, Position/Region, Effects und Besitz-/Teambezug. Mehrere Spieler können gemeinsam schützen; mehrere Goals/Spawnregionen sind möglich. Bewegliches Goal nur hypothetisch.

Gegner haben Ziel und einfache Bewegung (Mazing-Navigation oder Fixed Route); Fähigkeiten können ergänzt werden, keine ausgefeilte KI. Beim Erreichen: gegnerspezifischer Schaden an erreichtem Goal, danach Despawn. Andere Entfernungsursachen sauber unterscheiden. Keine Goldbelohnung für entkommene Gegner. OnGoalReached-Ereignis + DealDamage, DespawnSelf sind vorgeschlagene generische Effects. Exakte Regel für Überlauf-/Restschaden, Shield-Anwendung und gleichzeitiges Erreichen/Zerstören noch zu definieren.

## Vier explizite Wave-Modi

| Modus | Start nächste Wave |
|---|---|
| Clear | Wenn vorherige Wave vollständig erledigt, d.h. alle geplanten Spawns abgearbeitet und zugehörigen Gegner aufgelöst. |
| Timed | Nach konfiguriertem Intervall seit relevantem Start/Zeitpunkt, auch wenn Gegner verbleiben. |
| Clear + Delay | Wenn erledigt, beginnt konfigurierter Intermission-Timer. |
| Clear + Ready | Wenn erledigt, warten bis alle relevanten Spieler bereit sind. |

Der Dialog verwendet „vollständig besiegt“; die Behandlung entkommener/despawnter Gegner als erledigt ist ein nötiger Implementierungsvorschlag, damit Leak nicht dauerhaft blockiert. Regeln und Ready-Teilnehmerkreis bei Niederlage/Disconnect, erste Wave, letzte Wave und Reset der Ready-Flags noch klären.

Vorschlag: Wave-Entity mit ID/Sequenz, SpawnSchedule, StartConditions, State, Statistiken und ggf. Reward. Gegner referenzieren Wave. Keine einzige globale CurrentWave-Annahme. Relative/absolute Zeitbedingungen und AND/OR-Kombinationen sowie unabhängige regionale Sequenzen sind Erweiterungen. Bauphase muss auf relevante Sequenz/Region/Team bezogen werden, wenn Wellen überlappen. Auswertung rein in Simulationsticks. Siehe [Bauen](CONSTRUCTION.md).
