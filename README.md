# Supreme Defense 2

**Version:** 0.2.0 · **Meilenstein:** 02.1 – Rules Foundation · **Stand:** 20.12.2026

Supreme Defense 2 (SD2) ist das Konzept eines offenen, datengetriebenen, deterministischen Tower Defense mit RTS-artigen technischen Möglichkeiten, asymmetrischen Fraktionen, kooperativem Multiplayer und perspektivisch programmierbaren Verteidigungssystemen.

## Status und Nutzung

**Produktive Simulation und Rules:** SD2.Core, SD2.Simulation (Arch 3.2.0, stabile IDs/Relationen, immutable Frames, fixed ticks), SD2.Rules mit eingebetteten Defaults und JSON Schema, strict import/ordered patch/export, stabile Definition-IDs, immutable typed Definitionen und Rules-Hash; echte ECS-Instanziierung inkl. Child-Entities, StateHash v2 für Rules-Matches. 164 Tests je Debug/Release, bisherige CLI unverändert. Nutzer v0.1.0–v0.1.3 Windows bestätigt; v0.2.0 Abnahme offen. [Implementierung 02.1](docs/development/implementation/PHASE_021_RULES.md). Noch kein Tower-Defense-Gameplay, Session, Mod API, Save/Replay.

Technische Basis: C# 14/.NET 10 LTS (SDK 10.0.405), Arch 3.2.0 intern, später Godot 4.8 .NET. Historische [Experimente T01–T09](experiments/README.md) bleiben separat. Rendering Lab v0.0.5 wurde vom Nutzer unter Windows gestartet; keine neue Grafikdemo. Kein integrierter Gameplay-/Performance-Nachweis. 10k einfache bewegte Agents + 7–9 weitere Fixture-Entities im produktiven Loop: nach Hash-Puffer-Optimierung gepoolt p50/p95/p99 5,78/11,53/15,10 ms, 1,90 MB Thread-Allokationen/Tick; 900 Samples auf dem Linux-Testhost, kein Hardwareversprechen.

ZIP entpacken und den Ordner SupremeDefense2 in VS Code öffnen. Das Archiv enthält das lokale Git-Repository mit Historie und Tag v0.2.0. Es ist kein Remote konfiguriert. Für eine spätere Fortsetzung in einem anderen Chat das aktuelle vollständige Archiv bereitstellen und mit PROJECT_CONTEXT.md beginnen.

## Einstieg

- **[Technische Spezifikation – Abschluss Phase 00](docs/specification/README.md)**
- **[Foundation-Abschluss und nächste Phase 02.1](docs/specification/04_IMPLEMENTATION_PLAN.md)**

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

Entpacke das ZIP vollständig, öffne den Ordner mit `SupremeDefense2.sln` in VS Code. Benötigt [.NET 10 SDK x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (global.json 10.0.405 mit kompatiblen SDK-Patches), NuGet-Zugang für Erstrestore der Arch-/Testpakete, kein Godot.

```powershell
dotnet restore SupremeDefense2.sln --locked-mode -m:1
dotnet build SupremeDefense2.sln -c Release --no-restore -m:1
dotnet tests/SD2.Tests/bin/Release/net10.0/SD2.Tests.dll -noColor -failSkips
dotnet src/SD2.Headless/bin/Release/net10.0/SD2.Headless.dll --rules-demo
```

Erwartet: 164 Tests, `SD2_RULES_PASS` und Exit 0. Rules-Hash und State-Hashes wie im [02.1-Bericht](docs/development/implementation/PHASE_021_RULES.md); `--rules-export <new-file>`, `--rules-schema <new-file>`, `--rules-check`, `--rules-run <definition-id>`, optional `--base <file> --patch <file> ...`. Alter Stressnachweis mit `--validate`: `SD2_VERIFY_PASS`, `SD2_BENCH_PASS`, `SD2_PHASE01_PASS`. Hashes wie im [Bericht](docs/development/implementation/PHASE_014_VALIDATION.md), Timing/GC/Speicher maschinenabhängig. Nur Determinismus: `--verify`; vollständige Hashkette: `--chain [--seed 99] [--reverse]`; nur Lasttest: `--bench [--json] [--reverse]`. Vorgängerdemos `--sim [--seed 99]`, `--ecs`, `--demo [--seed 99]` unverändert. Debug durch Debug statt Release in beiden Pfaden und Build. `--help`, `--version`. Die PowerShell-Skripte scripts/build.ps1, scripts/test.ps1, scripts/run-headless.ps1 -Sim kapseln diesen Ablauf; nicht unter Windows ausgeführt. Der native xUnit Runner ist der verifizierte Standard. Optionales MTP dotnet test scheiterte 01.1 an Umgebungs-IPC; nicht erneut geprüft.

Separates selbstenthaltenes Win-x64-Headless-Archiv: vollständig entpacken und `Run Demo.cmd` starten, oder PowerShell: `.\SD2.Headless.exe --rules-demo`. Kein SDK/Godot erforderlich. Noch kein Spiel. Historische Grafik- und CLI-Tests siehe [Experimente](experiments/README.md).

## Lizenz

Eigener Programmcode: **Apache-2.0**, vom Projektinhaber bestätigt. [LICENSE](LICENSE) und [Lizenzumfang](LICENSE-SCOPE.md). Dokumentation, separate Rules-/Kartendaten, Assets und Drittanbieterbedingungen separat; keine öffentliche Veröffentlichung oder Steam-Integration.
