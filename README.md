# Supreme Defense 2

**Version:** 0.0.6 · **Meilenstein:** 00.4 – Technische Spezifikation · **Stand:** 19.12.2026

Supreme Defense 2 (SD2) ist das Konzept eines offenen, datengetriebenen, deterministischen Tower Defense mit RTS-artigen technischen Möglichkeiten, asymmetrischen Fraktionen, kooperativem Multiplayer und perspektivisch programmierbaren Verteidigungssystemen.

## Status und Nutzung

Dieses Release enthält die vollständige Dokumentation und **ausführbare technische Experimente** unter [experiments/](experiments/README.md), noch keine spielbare Engine. T01–T09 praktisch auf Linux x64 untersucht. Bestätigte technische Basis: C# 14 / .NET 10 LTS (SDK 10.0.405), Godot 4.8 .NET, Arch 3.2.0. **[Rendering Lab](experiments/T07.Rendering/README.md)** – interaktiver Godot-Prototyp mit Strategic Zoom, 4096² Demo-Welt, 1k/10k/50k synthetischen Agenten, LOD, Auswahl und Live-Telemetrie; Linux Headless-API- und CPU-Tests erfolgreich, Windows GUI vom Nutzer in v0.0.4 erfolgreich getestet (50k synthetische Agenten fast durchgängig 60 FPS, informell). **[T08 Harness](experiments/README.md)**: Regression vorheriger Probes in Debug/Release, JSON/JUnit XML, 3×18 CPU-Szenarien mit Rohsamples. Kein FPS-Versprechen, keine integrierte Produktionsengine. Details: [T07](docs/development/evaluation/T07_RENDERING.md), [T08](docs/development/evaluation/T08_TEST_BENCHMARKS.md), [Evaluierungsplan T01–T09](docs/development/TECHNICAL_EVALUATION.md). T09: selbstenthaltener Windows-x64-Release-Export, Linux-Export-Smoke, Paketprüfung, Lizenzinventar und Steam-Plan. Der Nutzer hat v0.0.5 unter Windows erfolgreich gestartet. v0.0.6: technische Spezifikation und vollständiger implementierbarer Plan für Phase 01, kein neues Rendering-Binary. [Build & Distribution](docs/development/release/BUILD_AND_DISTRIBUTION.md) · [T09](docs/development/evaluation/T09_BUILD_DISTRIBUTION.md).

ZIP entpacken und den Ordner `SupremeDefense2` in VS Code öffnen. Das Archiv enthält das lokale Git-Repository mit Historie und Tag `v0.0.6`. Es ist kein Remote konfiguriert. Für eine spätere Fortsetzung in einem anderen Chat das aktuelle vollständige Archiv bereitstellen und mit `PROJECT_CONTEXT.md` beginnen.

## Einstieg

- **[Technische Spezifikation – Abschluss Phase 00](docs/specification/README.md)**
- **[Nächste Implementierung: Phase 01.1, Akzeptanzkriterien](docs/specification/04_IMPLEMENTATION_PLAN.md)**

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

Installiere das [.NET 10 x64 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) und optional [Godot 4.8 .NET](https://godotengine.org/download/archive/4.8-stable/). Im Repository-Ordner: `dotnet run -c Release --project experiments/T02.Ecs/T02.Ecs.csproj`. Weitere Befehle und erwartete Ergebnisse in der [Experimentanleitung](experiments/README.md), einschließlich PowerShell-Skripten für T01–T08. Für Softwareentwicklung und den grafischen Test: `.\scripts\start-rendering-lab.ps1 -GodotExe "C:\Tools\Godot\Godot_v4.8-stable_mono_win64_console.exe"` (Pfad anpassen). Dies sind Tests, kein Spiel.

## Lizenz

Eigener Programmcode: **Apache-2.0**, vom Projektinhaber bestätigt. [LICENSE](LICENSE) und [Lizenzumfang](LICENSE-SCOPE.md). Dokumentation, separate Rules-/Kartendaten, Assets und Drittanbieterbedingungen separat; keine öffentliche Veröffentlichung oder Steam-Integration.
