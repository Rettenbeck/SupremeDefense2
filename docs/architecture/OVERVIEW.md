# Architekturübersicht

Konzeptstand, keine Implementierung. Ziel: deterministische, headless-fähige C#-Simulation mit einem austauschbaren Grafik-Frontend. T01/T02 vom Nutzer bestätigte Basis: C# 14/.NET 10, Godot 4.8 .NET, Arch 3.2.0, praktisch in Linux-Headless-Spikes geprüft; Windows-Rendering-Lab v0.0.5 vom Nutzer erfolgreich gestartet. T03–T06 weitere ADR-Vorschläge, siehe [Determinismus](DETERMINISM.md)/[Navigation](NAVIGATION.md)/[Rules](RULES.md)/[Multiplayer](MULTIPLAYER.md). Siehe [T01](../development/evaluation/T01_RUNTIME_AND_GODOT.md) und [T02](../development/evaluation/T02_ECS.md). Godot-Nodes nicht als Simulations-Entities benutzen. Alle Modi (Singleplayer, Server-Host, Replay, Tests) nutzen dieselbe Simulation.

```mermaid
flowchart TD
    UI[Godot Client: Rendering, UI, Audio] --> SES[Session / Command Layer]
    CLI[Headless Host / CLI / Tests] --> SES
    NET[Network Transport] --> SES
    SES --> SIM[Deterministic Simulation]
    RULE[Effective Rules / Registry] --> SIM
    MOD[Registered Simulation Mods] --> SIM
    SIM --> READ[Read-only Views / Simulation Events]
    READ --> UI
    SIM --> PERSIST[Snapshot / Replay / State Hash]
    PERSIST --> SES
```

Die Pfeile illustrieren konzeptionellen Datenfluss, nicht endgültige Assembly-Abhängigkeiten. UI sendet Commands statt direkter Writes; Darstellung darf interpolieren. Session ordnet Participants zu Playern, steuert Ticks und geordnete Batches; Simulation validiert Gameplay und mutiert State. Tools können Headless lesen. Externe Mods werden explizit aktiviert/registriert. Grafik- und Audioeffekte sind aus Simulationsereignissen ableitbar.

## Historische Modulkandidaten (noch keine Projekte)

Aktuelle konkrete Arbeitsbaseline und Dependency-Graph: [Spezifikation 01](../specification/01_ARCHITECTURE.md). Die folgende frühe Tabelle ist Orientierung, keine abweichende bindende Projektstruktur.

| Modul | Rolle |
|---|---|
| SD2.Core | Entity IDs, ECS-Abstraktion wo sinnvoll, deterministische Mathematik/RNG |
| SD2.Simulation | Spielsysteme, Commands, Abilities, Navigation, Combat, Economy |
| SD2.Rules | Definitionen, Registry, Schema, Merge und Validierung |
| SD2.Persistence | Serialisierung, Snapshots, Replay, Migration/Hash |
| SD2.Network | Session-/Transport-Protokoll, Lobby, Verteilung |
| SD2.ModApi | Registrierbare Mechanismen, isolierte öffentliche API |
| SD2.Client | Godot .NET, Eingaben, Rendering, UI, Audio |
| SD2.Server | Headless Betriebsmodus/Host |
| SD2.Tools | Export, Prüfungen, Replay/Balance/Debugging |
| tests/, benchmarks/, content/, scripts/ | Tests, Benchmarks, Quellen der eingebetteten Regeln, Build/Run/Package |

Nicht jedes Modul sofort in separate Assembly. Vermeide Zyklen insbesondere zwischen Definitions-/Runtime-Typen und Serialisierung. Entscheidungen über ECS-Library, Typregistrierung und Serialisierung nach Spike. Keine Abhängigkeit von Godot-Typen im autoritativen State. Frontend nutzt Read Models/Events statt alle Entity-Nodes (Rendering batching). Vermeide notwendige Remote-Dienste offline. Siehe [ECS](ECS.md), [Determinismus](DETERMINISM.md), [Rules](RULES.md), [Multiplayer](MULTIPLAYER.md), [Persistence](PERSISTENCE.md).
