# Supreme Defense 2

**Version:** 0.1.0 · **Meilenstein:** 01.1 – Simulation Foundation · **Stand:** 20.12.2026

Supreme Defense 2 (SD2) ist das Konzept eines offenen, datengetriebenen, deterministischen Tower Defense mit RTS-artigen technischen Möglichkeiten, asymmetrischen Fraktionen, kooperativem Multiplayer und perspektivisch programmierbaren Verteidigungssystemen.

## Status und Nutzung

**Erster produktiver Code** in `src/SD2.Core` und `src/SD2.Headless`. Numerische Basis, EntityId/Tick, Fixed6/Vec2/GridBounds, RateAccumulator und PCG32, keine ECS-World oder spielbare Engine. `tests/SD2.Tests`: xUnit v3 4.0.4, 73 Testfälle in Debug und Release; alle bestanden. 42/42 bisherige T01–T08-Regressionsprüfungen. [Implementierung 01.1 und Nachweise](docs/development/implementation/PHASE_011_FOUNDATION.md). Headless Demo kann unabhängig von Godot ausgeführt werden.

Technische Basis: C# 14/.NET 10 LTS (SDK 10.0.405), später Arch 3.2.0 und Godot 4.8 .NET. Historische [Experimente T01–T09](experiments/README.md) bleiben separat. Rendering Lab v0.0.5 wurde vom Nutzer unter Windows gestartet; keine neue Grafikdemo. Kein integrierter Gameplay-/Performance-Nachweis.

ZIP entpacken und den Ordner `SupremeDefense2` in VS Code öffnen. Das Archiv enthält das lokale Git-Repository mit Historie und Tag `v0.1.0`. Es ist kein Remote konfiguriert. Für eine spätere Fortsetzung in einem anderen Chat das aktuelle vollständige Archiv bereitstellen und mit `PROJECT_CONTEXT.md` beginnen.

## Einstieg

- **[Technische Spezifikation – Abschluss Phase 00](docs/specification/README.md)**
- **[Nächste Implementierung: Phase 01.2, Akzeptanzkriterien](docs/specification/04_IMPLEMENTATION_PLAN.md)**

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

## Produktivprojekt – Build, Tests und Demo

Entpacke das ZIP vollständig, öffne den Ordner mit `SupremeDefense2.sln` in VS Code. Benötigt [.NET 10 SDK x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (global.json 10.0.405 mit kompatiblen SDK-Patches), NuGet-Zugang für Erstrestore der Testpakete, kein Godot.

```powershell
dotnet restore SupremeDefense2.sln --locked-mode -m:1
dotnet build SupremeDefense2.sln -c Release --no-restore -m:1
dotnet tests/SD2.Tests/bin/Release/net10.0/SD2.Tests.dll -noColor -failSkips
dotnet src/SD2.Headless/bin/Release/net10.0/SD2.Headless.dll --demo
```

Erwartet: 73 Tests bestanden, `SD2_FOUNDATION_PASS` und Exit 0. Debug durch `Debug` statt `Release` in beiden Pfaden und Build. Alternativer Seed: `--demo --seed 99`, `--help`, `--version`. Die PowerShell-Skripte `scripts/build.ps1`, `scripts/test.ps1`, `scripts/run-headless.ps1` kapseln diesen Ablauf; nicht unter Windows ausgeführt. Der native xUnit Runner ist der verifizierte Standard. `dotnet test` (MTP) ist optional und konnte in der Testumgebung wegen Named-Pipe-Beschränkung nicht ausgeführt werden.

Separates selbstenthaltenes Win-x64-Headless-Archiv: vollständig entpacken und `Run Demo.cmd` starten, oder PowerShell: `.\SD2.Headless.exe --demo`. Kein SDK/Godot erforderlich. Noch kein Spiel. Historische Grafik- und CLI-Tests siehe [Experimente](experiments/README.md).

## Lizenz

Eigener Programmcode: **Apache-2.0**, vom Projektinhaber bestätigt. [LICENSE](LICENSE) und [Lizenzumfang](LICENSE-SCOPE.md). Dokumentation, separate Rules-/Kartendaten, Assets und Drittanbieterbedingungen separat; keine öffentliche Veröffentlichung oder Steam-Integration.
