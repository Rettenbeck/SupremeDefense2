# Supreme Defense 2

**Version:** 0.3.0 · **Meilenstein:** 03.1 – Simulation Client · **Stand:** 23.12.2026

Supreme Defense 2 (SD2) ist das Konzept eines offenen, datengetriebenen, deterministischen Tower Defense mit RTS-artigen technischen Möglichkeiten, asymmetrischen Fraktionen, kooperativem Multiplayer und perspektivisch programmierbaren Verteidigungssystemen.

## Status und Nutzung

**Produktive Simulation, Rules und lokale Session:** SD2.Core, SD2.Simulation (Arch 3.2.0, stabile IDs/Relationen, immutable Frames, fixed ticks), SD2.Rules mit embedded Defaults/Schema/ordered Patches, SD2.Session mit separaten menschlichen Teilnehmern und Playern, shared Player, Admission/Sequenz, Pause; neue Rules-Wallet/Deploy-Ability, atomare Mehrressourcen-Kosten und Permission, tatsächlicher ECS-Spawn inkl. Children. StateHash v3, alte v1/v2-Ausgaben identisch. Zusätzlich SD2.Persistence: vollständige lesbare JSON-Snapshots inkl. Rules, ECS, Wallet, RNG, Pending; neu validierte World, Rules-Extraktion und neue Teilnehmerzuordnung. ReplayRecorder/ReplayLog/ReplayPlayer in SD2.Persistence: vollständiger Start-Snapshot, kanonische Batches plus Tickhash, frischer Prozess und Rules-Extraktion. Nutzer v0.1.0–v0.2.3 Windows bestätigt (inkl. gezieltem Replay-Desync). [Implementierung 02.4](docs/development/implementation/PHASE_024_REPLAY.md). Noch kein Tower-Defense-Gameplay, Netzwerk/Mod API/GUI-Replay.

**Neu: produktiver Godot-Client** in SD2.Client mit engineunabhängigem SD2.Presentation. Eine tatsächliche LocalSession, 1024 bewegte Fixture-Entities, 18 stationäre Türme/Deploy-Quellen, 4 geplante Commands (3 erfolgreich, 1 Gameplay-Reject). 601 StateHashes stimmen mit direkten Headless-Batches überein; Godot-Callbacks bei 30/120 festen Render-FPS geprüft. Strategic Zoom, MultiMesh, LOD, Pause/Restart, stabile Einzel-ID-Auswahl. [03.1](docs/development/implementation/PHASE_031_CLIENT.md). Windows-GUI-Abnahme v0.3.0 offen.

Technische Basis: C# 14/.NET 10 LTS (SDK 10.0.405), Arch 3.2.0 intern, Godot 4.8 .NET nur Client. Historische [Experimente T01–T09](experiments/README.md) bleiben separat. Rendering Lab v0.0.5 wurde vom Nutzer unter Windows gestartet; v0.3.0 nutzt stattdessen die echte Produktion. Kein integrierter Gameplay-/Performance-Nachweis. 10k einfache bewegte Agents + 7–9 weitere Fixture-Entities im produktiven Loop: nach Hash-Puffer-Optimierung gepoolt p50/p95/p99 5,78/11,53/15,10 ms, 1,90 MB Thread-Allokationen/Tick; 900 Samples auf dem Linux-Testhost, kein Hardwareversprechen.

ZIP entpacken und den Ordner SupremeDefense2 in VS Code öffnen. Das Archiv enthält das lokale Git-Repository mit Historie und Tag v0.3.0. Das zentrale [GitHub-Repository](https://github.com/Rettenbeck/SupremeDefense2) ist vereinbart; Archiv enthält keine Remote-Konfiguration. GitHub-Clone separat per git pull --ff-only origin main aktualisieren. Für eine spätere Fortsetzung in einem anderen Chat das aktuelle vollständige Archiv bereitstellen und mit PROJECT_CONTEXT.md beginnen.

## Einstieg

- **[Technische Spezifikation – Abschluss Phase 00](docs/specification/README.md)**
- **[Implementierungsplan und nächste Phase 03.2](docs/specification/04_IMPLEMENTATION_PLAN.md)**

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

Entpacke das ZIP vollständig, öffne den Ordner mit `SupremeDefense2.sln` in VS Code. Benötigt [.NET 10 SDK x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (global.json 10.0.405 mit kompatiblen SDK-Patches), NuGet-Zugang für Erstrestore der Arch-/Test-/GodotSharp-Pakete. Für den grafischen Source-Start wird Godot 4.8 .NET benötigt; zum Headless-Build genügt weiterhin das SDK (direkt SD2.Headless.csproj bauen).

```powershell
dotnet restore SupremeDefense2.sln --locked-mode -m:1
dotnet build SupremeDefense2.sln -c Release --no-restore -m:1
dotnet tests/SD2.Tests/bin/Release/net10.0/SD2.Tests.dll -noColor -failSkips
dotnet src/SD2.Headless/bin/Release/net10.0/SD2.Headless.dll --replay-demo
```

Erwartet: 301 Tests, `SD2_REPLAY_PASS` und Exit 0. Hashes wie im [02.4-Bericht](docs/development/implementation/PHASE_024_REPLAY.md). Frühere Rules-Demo `--rules-demo`; `--rules-export <new-file>`, `--rules-schema <new-file>`, `--rules-check`, `--rules-run <definition-id>`, optional `--base <file> --patch <file> ...`. Alter Stressnachweis mit `--validate`: `SD2_VERIFY_PASS`, `SD2_BENCH_PASS`, `SD2_PHASE01_PASS`. Hashes wie im [Bericht](docs/development/implementation/PHASE_014_VALIDATION.md), Timing/GC/Speicher maschinenabhängig. Nur Determinismus: `--verify`; vollständige Hashkette: `--chain [--seed 99] [--reverse]`; nur Lasttest: `--bench [--json] [--reverse]`. Vorgängerdemos `--sim [--seed 99]`, `--ecs`, `--demo [--seed 99]` unverändert. Debug durch Debug statt Release in beiden Pfaden und Build. `--help`, `--version`. Die PowerShell-Skripte scripts/build.ps1, scripts/test.ps1, scripts/run-headless.ps1 -Sim kapseln diesen Ablauf; nicht unter Windows ausgeführt. Der native xUnit Runner ist der verifizierte Standard. Optionales MTP dotnet test scheiterte 01.1 an Umgebungs-IPC; nicht erneut geprüft.

Separates selbstenthaltenes Win-x64-Headless-Archiv: vollständig entpacken und `Run Demo.cmd` starten, oder PowerShell: `.\SD2.Headless.exe --replay-demo`. Kein SDK/Godot erforderlich. PowerShell muss sich im Ordner der EXE befinden; aus dem Source-Root alternativ `dotnet run --project src/SD2.Headless -c Release -- --replay-demo`. Noch kein Spiel. Historische Grafik- und CLI-Tests siehe [Experimente](experiments/README.md).

## Lizenz

Eigener Programmcode: **Apache-2.0**, vom Projektinhaber bestätigt. [LICENSE](LICENSE) und [Lizenzumfang](LICENSE-SCOPE.md). Dokumentation, separate Rules-/Kartendaten, Assets und Drittanbieterbedingungen separat; keine öffentliche Veröffentlichung oder Steam-Integration.

Snapshot-CLI: `--snapshot-demo save.json` erzeugt einen tatsächlichen Spielstand bei Tick 217; `--snapshot-check save.json`, `--snapshot-extract-rules save.json rules.json`, `--snapshot-resume save.json 383` (leere Batches). Neue Ausgabedateien erforderlich. Vorherige Session-Demo: `--session-demo`. Details und Beispiel im [02.3-Bericht](docs/development/implementation/PHASE_023_SNAPSHOT.md).

Replay-CLI: `--replay-demo replay.json`, `--replay-demo --from-save suffix.json`, `--replay-check replay.json`, `--replay-extract-rules replay.json extracted.json`, `--replay-chain replay.json`. Vollständige Replay-Verifikation in neuer World, Export der Hashkette. [02.4-Bericht](docs/development/implementation/PHASE_024_REPLAY.md).

## Grafischer Client (03.1)

Das separate Win-x64-Client-ZIP vollständig entpacken und `SD2.Client.exe` starten. Das Headless-ZIP bleibt separat; keine SDK-/Editorinstallation für die Exporte erforderlich. Mausrad am Cursor, RMB/MMB ziehen, LMB echte Entity-ID auswählen, Overview/Restart/Pause, Auto LOD/Individuals. Nach 600 Ticks bleibt der State stehen; Restart ist ein neues Match. Karte ist visuelle 4096²-Testfläche, keine Navigation.

Source: `dotnet build src/SD2.Client/SD2.Client.csproj -c Debug` und Godot 4.8 .NET mit `--path src/SD2.Client` starten (nach erstem Editor-Import). Reproduktionsvergleich, aus den jeweils vollständig entpackten Verzeichnissen:

```powershell
.\SD2.Client.console.exe --headless --quit-after 600 -- --smoke
.\SD2.Headless.exe --client-chain
```

Beide geben 601 Hashzeilen, identische `chain_sha256` und `SD2_CLIENT_CHAIN_PASS` aus. Zusätzlich Client: `SD2_CLIENT_RENDER_PASS` und `SD2_CLIENT_SMOKE_PASS`. Vollständige Prüfschritte, Limits und erwartete Hashes: [03.1](docs/development/implementation/PHASE_031_CLIENT.md).
