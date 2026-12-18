# Supreme Defense 2

**Version:** 0.0.2 · **Meilenstein:** 00.3.2 – Determinismus und Navigation · **Stand:** 18.12.2026

Supreme Defense 2 (SD2) ist das Konzept eines offenen, datengetriebenen, deterministischen Tower Defense mit RTS-artigen technischen Möglichkeiten, asymmetrischen Fraktionen, kooperativem Multiplayer und perspektivisch programmierbaren Verteidigungssystemen.

## Status und Nutzung

Dieses Release enthält die vollständige Projektdokumentation und **ausführbare technische Experimente** unter [experiments/](experiments/README.md), noch keine spielbare Engine. T01–T04 wurden recherchiert und praktisch auf Linux x64 untersucht. Bestätigte technische Basis: C# 14 / .NET 10 LTS (SDK 10.0.405), Godot 4.8 .NET, Arch 3.2.0. Windows x64/VS Code als Ziel; echter Windows-Run und Godot-Export offen. Neu: unabhängige Arch-Simulation (600 Ticks, Snapshot/Replay/Hash-Diff) und Grid/Flow Field/Build-/Spatial-Experimente auf 4096². Vollständige Neuberechnung großer Karten und dichte Range-Queries sind gemessene Engpässe. Mehr Details: [T03](docs/development/evaluation/T03_DETERMINISM.md), [T04](docs/development/evaluation/T04_NAVIGATION.md), [T01](docs/development/evaluation/T01_RUNTIME_AND_GODOT.md), [T02](docs/development/evaluation/T02_ECS.md).

ZIP entpacken und den Ordner `SupremeDefense2` in VS Code öffnen. Das Archiv enthält das lokale Git-Repository mit Historie und Tag `v0.0.2`. Es ist kein Remote konfiguriert. Für eine spätere Fortsetzung in einem anderen Chat das aktuelle vollständige Archiv bereitstellen und mit `PROJECT_CONTEXT.md` beginnen.

## Einstieg

- [Projektgedächtnis und aktueller Stand](PROJECT_CONTEXT.md)
- [Arbeitsanweisungen](AGENTS.md)
- [Vision und Nichtziele](docs/VISION.md)
- [Anforderungskatalog mit IDs](docs/REQUIREMENTS.md)
- [Entscheidungsprotokoll](docs/DECISION_LOG.md)
- [Offene Fragen](docs/OPEN_QUESTIONS.md)
- [Roadmap](docs/ROADMAP.md)
- [Begriffe](docs/GLOSSARY.md)
- [Architekturübersicht](docs/architecture/OVERVIEW.md)
- [Technische Evaluierung](docs/development/TECHNICAL_EVALUATION.md)
- [Risiken](docs/RISKS.md)
- [Bekannte Einschränkungen](docs/KNOWN_ISSUES.md)
- [Änderungshistorie](CHANGELOG.md)

## Technische Tests

Installiere das [.NET 10 x64 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) und optional [Godot 4.8 .NET](https://godotengine.org/download/archive/4.8-stable/). Im Repository-Ordner: `dotnet run -c Release --project experiments/T02.Ecs/T02.Ecs.csproj`. Weitere Befehle und erwartete Ergebnisse in der [Experimentanleitung](experiments/README.md), einschließlich PowerShell-Skripten für T01/T02 und T03/T04. Dies sind Tests, kein Spiel.

## Lizenz

Open Source ist als Projektziel abgestimmt. Eine konkrete Lizenz für Software, Dokumentation und Assets ist noch nicht gewählt; das ist keine Lizenzfreigabe. Keine öffentliche Veröffentlichung oder Steam-Integration ist in diesem Release erfolgt.
