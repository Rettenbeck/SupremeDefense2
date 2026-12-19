# Technische Spezifikation – Abschluss Phase 00 (v0.0.6)

19.12.2026 · **Implementierungsbaseline zur Freigabe und iterativen Erprobung**, kein finaler API-/Formatvertrag und keine Produktionsengine. Der Projektinhaber hat den weiteren Übergang genehmigt, den Windows-Export v0.0.5 erfolgreich gestartet und für den Programmcode Apache-2.0 gewählt. Die detaillierten technischen Festlegungen dieser Spezifikation sind begründete Arbeitsentscheidungen der KI; sie können anhand realer Tests geändert werden.

## Einstieg
| Dokument | Verbindlicher Inhalt für die Planung (nicht Implementierungsnachweis) |
|---|---|
| [01 Architektur und Module](01_ARCHITECTURE.md) | Assembly-Grenzen, Ownership, Datenfluss, Projektlayout, Laufzeitidentität |
| [02 Simulationsvertrag](02_SIMULATION_CONTRACT.md) | IDs & Relationen, atomare Commands, numerische Semantik, Tick-/Systemorder, Fehler- und Hashregeln |
| [03 Subsystemverträge](03_SUBSYSTEM_CONTRACTS.md) | Rules/Mods, Persistence, Netz, Karte/Navigation, Kampf/Wirtschaft, Rendering, UI/Automation |
| [04 Implementierungsplan](04_IMPLEMENTATION_PLAN.md) | Phase 01 bis First Playable, detaillierte Teiliterationen und prüfbare Gates, Rest-Roadmap |
| [05 Anforderungszuordnung](05_TRACEABILITY.md) | Alle stabilen Anforderungen, vorgesehene erste Validierungs-/Umsetzungsphase (nicht erledigt) |
| [06 Engineering-Vertrag](06_ENGINEERING.md) | Build, Tests, Fehlerdiagnose, Performance, Versions- und Freigabeprozess |

## Rangfolge und Abgrenzung
1. Explizite Nutzerentscheidung, [Anforderungen](../REQUIREMENTS.md)/[Decision Log](../DECISION_LOG.md), [offene Fragen](../OPEN_QUESTIONS.md).
2. Dieses Dokumentpaket spezifiziert die technische Arbeitsbaseline; bei Konflikt mit älteren Architektur-Skizzen/Probes gilt der neue Arbeitsentwurf, soweit er keine Nutzeranforderung verändert. Historische ADRs dokumentieren ihre damaligen Versuche; [ADR-Index](../adr/README.md) nennt den aktuellen Status.
3. [T01–T09](../development/TECHNICAL_EVALUATION.md) sind Evidenz für Teilprobleme. Keine Garantie für das integrierte Spiel. Kein Code aus einem Spike muss unverändert übernommen werden.
4. Normworte MUSS/SOLL bezeichnen die vorgeschlagene prüfbare Implementierung, noch keinen Nachweis. Konkrete Namen sind Kandidaten, nicht eingefrorene öffentliche Mod-API. Ungelöste, folgenschwere Gameplay-/Produktentscheidungen vor der betroffenen Implementierung klären.

## Technische Grundentscheidungen
- C# 14/.NET 10 LTS, SDK 10.0.405, Arch 3.2.0 intern, Godot 4.8 .NET ausschließlich Client; Windows x64 Ziel. Linux x64 als Entwicklungs-/Headless-Testplattform.
- Stabile numerische IDs, strukturbezogener optionaler Parent, explizite Besitz-/Team-/Attributionsrelationen. Jede Match-Instanz hat eigenen State; keine globalen Sim-Singletons.
- 30 TPS als Startkonfiguration, Fixed6 (int64, Int128), PCG32 getrennte Streams; deterministische Transaktionen und kanonische Zustandsprüfung. Keine Wall-Time in Systemlogik, kein Netzwerk/Rendering im Core.
- Ein kanonischer Tickvertrag und gemeinsamer Commandpfad für Offline, Netzwerk und Replay. Abstraktionsgrenzen früh, neue Mechanismen erst wenn realer Anwendungsfall.
- Rules eingebettet/patchbar; Save/Replay enthalten die effektiven Rules und Simulationsidentität. Registry beim Matchstart einfrieren; keine automatische Aktivierung fremder Code-Mods.
- Navigation auf flacher Karte: unabhängige Terrainflags, Fixed Routes und shared fields. Große globale Rebuilds sind **offenes Performancegate**; keine Behauptung, T04 reiche für volle Karte.
- Strategic Zoom/Read Models/LOD unabhängig von Simulation. Benutzer hat die synthetische 50k-Demo bei fast 60 FPS beobachtet, kein Gameplay- oder Hardware-Benchmark.
- Open Source: [Apache-2.0 für Code](../../LICENSE-SCOPE.md); keine Veröffentlichung/Steam-Aktivierung, Asset-/Dokumentationsrechte separat.

## Abschlusskriterien Phase 00.4
Konsolidierte Spezifikation inklusive expliziter Nichtziele, referenzierte Evidenz aller T-Spikes, 119 unveränderte Requirements-IDs inkl. Zuordnung, detaillierte prüfbare Phase-01-Planung, Lizenz-/Windows-Feedback, dokumentierte Restrisiken, sauberes getaggtes vollständiges Repository. Produktionscode beginnt erst nach diesem Stand in Phase 01.

[Validierungsbericht 00.4](../../experiments/results/PHASE-004-validation.md) (42/42 bestehende Tests, T09 Selftest und Dokuprüfung).
