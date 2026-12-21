# Commands, Abilities, Effects

REQ-CMD-001–004, REQ-BUFF-001–003. Command ist eine Absicht, nicht eine frei erlaubte Zustandsmutation. Ability beschreibt verfügbare Handlung einer Entity; Condition prüft Voraussetzungen, Permission ausführenden Player, Effect bewirkt State-Änderung, Modifier verändert effektive Werte. Command- und eventbasierte Verarbeitung muss deterministisch sein.

## Ablauf

Participant → Session-Autorisierung für actingPlayer → kanonisch zugeordneter Tick/Seq → Gameplay-Validator (Quelle, Ability, Permission, Parameter, Targets, Conditions, Ressourcen, Cooldown, Platzierung etc.) → atomarer Commit → Simulationsereignisse/Read Model. Ablehnung hat keine Teilwirkungen. Mehrere Menschen desselben Players können konkurrieren; erster gültiger Command in verbindlicher Reihenfolge gewinnt, folgender kann scheitern. Logformat für abgelehnte Commands und Rejections offen; Replay muss alle entscheidenden Eingaben rekonstruieren. Keine UI-/Netzwerk-/Automations-Sonderwege.

Beispiel (kein Schema):
```json
{"tick":1500,"actingPlayer":2,"abilityId":"core:build_tower","sourceEntity":480,"target":{"x":128,"y":64}}
```

Ability-Permission kann Owner, Team, feindliche Spieler, jeden aktiven Player oder Simulation erlauben. Beispiel: Gegner hat Defense Stance, +50% Resistenz/−30% Speed, durch feindlichen Player auslösbar. Definition bestimmt Kostenpayer (actingPlayer, Owner oder anderer autorisierter Ressourcenpool), nicht blind vom Source ableiten. Teilnehmerrechte für gemeinsam gesteuerten Player zunächst gleich; optionale spätere Rollen.

## Mechanismen

Beispiele: SpawnEntity, DestroyEntity/Despawn, DealDamage, Heal, ApplyBuff, GrantAbility, GrantTechnology, TransferOwnership, ModifyResource, Teleport, TriggerAbility. ChangeComponent nur über geprüfte typisierte Operationen, nicht als beliebiger Zugriff. Conditions für Scope/Tag/Capability/Tech, Wave Phase, BuildArea, Resource, Zahl/Abstand/HP. Effects können Events auslösen und weitere Effects anstoßen; feste Order, Budget/Tie-Break, konfigurierbare Stacking-/Triggerregeln. JSON konfiguriert bekannte Mechanismen; neuer Mechanismus darf C#-System/Mod erfordern. Kein universeller Interpreter auf Vorrat.

Ein Beispiel: Build Command validiert Kosten und Voraussetzungen, startet ProductionJob, später separater Place Command; OnGoalReached verursacht Schaden und despawnt, Kill-Event verteilt Reward. Auto-Cast/Programme nutzen dieselbe Autorisierung und Ausführung.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/02_SIMULATION_CONTRACT.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

**01.3:** typed SampleCommand DeployMarker/RemoveMarker, CommandBatch copied, whole shape validiert, positive ascending seq (gap erlaubt); per-command typed rejects und separate SystemReceipt, authorized effective owner nur für Fixture; kein Session-Auth oder Ability-System. Details [01.3](../development/implementation/PHASE_013_SIMULATION.md).

**02.2:** produktive typed DeployDefinitionCommand, lokale Session-Admission vs Gameplay-Receipt, Actor-Payer, Owner/Team/Enemy/AnyPlayer, atomare Kosten-/Spawnplanung. Eine konkrete Ability, keine universelle Effect-/Condition-Sprache. [02.2](../development/implementation/PHASE_022_SESSION.md).
