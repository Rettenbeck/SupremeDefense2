# Architecture Decision Records (ADRs)

In v0.0.6: [0001 Runtime/Godot](0001-language-and-runtime.md) und [0002 ECS](0002-ecs-storage.md) als technische Basis **akzeptiert**; [0003 Determinismus](0003-deterministic-simulation.md) und [0004 Navigation](0004-navigation-and-spatial-index.md), [0005 Rules/Modding](0005-rules-persistence-mod-registry.md), [0006 Session/Netzwerk](0006-session-lockstep-transport.md) und [0007 Rendering](0007-render-read-model-strategic-zoom.md), [0008 Test-Harness](0008-test-and-benchmark-harness.md) sowie [0009 Build/Distribution](0009-build-distribution.md) **vorgeschlagen**, Linux-Probes bestanden. Nutzer-GUI v0.0.4 erfolgreich; Win64-Export statisch validiert, v0.0.5 Windows-Run vom Nutzer bestätigt. Konzeptionelle Entscheidungen stehen im [Decision Log](../DECISION_LOG.md), weitere Kandidaten im [Evaluierungsplan](../development/TECHNICAL_EVALUATION.md).

Bei tatsächlicher Entscheidung fortlaufende Dateien `0001-language-and-runtime.md`, `0002-simulation-architecture.md` usw. (Nummerierung nach Erstellungsreihenfolge). Keine Platzhalter als akzeptierte Entscheidung ausgeben.

## Vorlage
- Titel/Datum/Status (vorgeschlagen, akzeptiert, ersetzt)
- Kontext, Requirements-IDs
- Alternativen und Prüfung (Quellen/Versionen/Prototyp/Messwerte)
- Entscheidung und Begründung
- Konsequenzen, Risiken, Kompatibilität, Reversibilität
- Offene Punkte und Verifikation
- Ersetzt / ersetzt durch

- [0010 Produktionsgrenzen, Lifecycle und Tick-Vertrag](0010-production-boundaries-and-tick-contract.md): Arbeitsbaseline (V) aus T01–T09, Gates in Phase 01. ADR 0003–0009 sind historische Vorschlags-/Evidenzdokumente; konkrete Baseline in [Spezifikation](../specification/README.md), Restfragen nicht eingefroren.
- [0011 Projekt-Code-Lizenz](0011-project-code-license.md): **akzeptiert**, Apache-2.0 für eigenen Code durch Nutzer.
