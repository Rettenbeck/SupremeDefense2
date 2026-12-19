# Technische Experimente – Phase 00.3.1–00.3.4

Keine Produktionsengine, keine Spielmechaniken oder finale API. Diese Projekte sind reproduzierbare Prüfungen für T01 bis T08, später ggf. Referenz/Regression, nicht blind ins Produkt übernehmen. Quelle und Messprotokolle sind versioniert; SDK, Build-Caches, heruntergeladene NuGet-Pakete und Binärartefakte werden nicht ausgeliefert.

## Voraussetzungen
- Windows x64 (primäre Zielplattform) oder Linux x64; .NET 10 SDK 10.0.405 oder kompatibler späterer Patch derselben Featureband, gemäß global.json.
- Für T01 Godot-Test: [Godot 4.8 .NET](https://godotengine.org/download/archive/4.8-stable/), **nicht Standard-Godot**. Für Windows die x64 .NET-Edition; Konsolen-Executable für Headless-Ausgabe.
- Internetzugriff zur Wiederherstellung der gepinnten NuGet-Abhängigkeiten.
- Terminal im Repository-Hauptverzeichnis. Installations-/Downloadlinks: [T01](../docs/development/evaluation/T01_RUNTIME_AND_GODOT.md).

## Schnelltest
In PowerShell (die Windows-Skripte sind vorbereitet, aber auf dieser Linux-Testmaschine nicht ausgeführt):
```powershell
.\scripts\test-technical-probes.ps1
# optional inkl. Godot, Pfad auf deine entpackte .NET-Edition anpassen
.\scripts\test-technical-probes.ps1 -GodotExe "C:\Tools\Godot\Godot_v4.8-stable_mono_win64_console.exe"
```
Alternativ die Einzelbefehle unten ausführen. Kein Godot nötig für CLI und ECS.

### T01
```powershell
dotnet --version
dotnet run -c Release --project experiments/T01.Runtime/ProbeCli/ProbeCli.csproj
dotnet build -c Debug experiments/T01.Runtime/ProbeGodot/ProbeGodot.csproj
```
Godot .NET (ggf. Pfad statt "godot" verwenden) importieren und Headless-Smoke ausführen:
```powershell
godot --headless --path experiments/T01.Runtime/ProbeGodot --editor --import
godot --headless --path experiments/T01.Runtime/ProbeGodot --quit-after 600 -- --smoke
```
Beide Hosts müssen jeweils SD2_PROBE_HASH und SD2_ARCH_HASH mit D3C61576D53F025E4CB8050B2691D999BF94B6DB93611A2278BF3CA9DF6E1CA3 melden. Im Godot Editor zum Sichttest das Projekt importieren, bauen und F6/F5 (Main Scene) starten; ein einfaches Label zeigt den Hash. Kein Spiel. Der separate .NET CLI-Host lässt sich ohne Godot ausführen.

### T02
```powershell
dotnet restore experiments/T02.Ecs/T02.Ecs.csproj --locked-mode
dotnet run -c Release --project experiments/T02.Ecs/T02.Ecs.csproj --no-restore
dotnet build -c Release experiments/T02.Mod/T02.Mod.csproj
dotnet run --no-build -c Release --project experiments/T02.Ecs/T02.Ecs.csproj -- --mod Arch after experiments/T02.Mod/bin/Release/net10.0/T02.Mod.dll
```
Vier Kandidaten prüfen Hash/Roundtrip mit 17.509 Entities, 10.000 Gegnern, 5.000 Projektilen; alle müssen gleichen Hash C992E8C0E7B19FC41054138A7C1EC141821D5F775247C0CFBB61ED9D186B6EDE erzeugen. Native Query-Reihenfolge ist nicht kanonisch. Laufzeitwerte abhängig von Hardware/OS; nicht mit Grenzwerten gleichsetzen. Option `-- --candidate Arch` (oder SimpleColumns, Friflo, Flecs.NET) wählt einen Backend-Test. Bei Einzelwahl fehlt der Cross-Backend-Vergleich (alle individuellen Assertions laufen).
Mod-Tests einzeln in frischen Prozessen für Arch/Friflo/Flecs.NET und before/after; Ausgabe JSON success true/false. Für Friflo after wurde false beobachtet; siehe [T02-Mod-Ergebnis](results/T02-mod.txt). Negative Probe ist erwartbares Ergebnis der Untersuchung, kein Spielbug. Die Mod-CLI gibt auch bei fehlgeschlagenem Modtest einen JSON-Bericht aus; Script prüft die erwarteten Statuswerte. Kein Hot Reload-Versprechen.

Ergebnisse und Einschränkungen:
- [T01-Evaluierung](../docs/development/evaluation/T01_RUNTIME_AND_GODOT.md)
- [T02-Evaluierung](../docs/development/evaluation/T02_ECS.md)
- [Messprotokolle](results/)

## Phase 00.3.2: T03 / T04

```powershell
dotnet restore experiments/T03.Determinism/T03.Determinism.csproj --locked-mode
dotnet run -c Release --project experiments/T03.Determinism/T03.Determinism.csproj -- artifacts/T03
dotnet run -c Release --no-build --project experiments/T03.Determinism/T03.Determinism.csproj -- --replay artifacts/T03/replay.json
dotnet restore experiments/T04.Navigation/T04.Navigation.csproj --locked-mode
dotnet run -c Release --project experiments/T04.Navigation/T04.Navigation.csproj --no-restore
# oder zusammen:
.\scripts\test-phase-0032.ps1
```

T03 erzeugt snapshot.json und replay.json in angegebenem Ordner (Vorsicht: vorhandene gleichnamige Dateien darin werden überschrieben). Erwartet NUMERIC_PASS, COMMAND_PASS, SIM_PASS, REPLAY_PASS, DESYNC_PASS und finalen Replayhash ED7C6E6E3BDD2DFFE61466876B51AC22C7C8333527EBF5C8C347AF46A71426CD. Der zweite Prozess liest und prüft das Replay rückwärts erzeugt. [Beispieldateien](fixtures/T03/) sind bereits im Repository vorhanden.
T04 prüft unabhängige BFS-Oracle und A*, rechtmäßige/ungültige Bauten, Rollback/Verkauf, Fixed Route, kontinuierliche Bewegung, große 4096²-Map und Spatial-Queries (inkl. nearest-Ties); endet NAVIGATION_PASS. Der größte Validator hält 208 MiB reine Karten-/Field-/Queue-Arrays plus zusätzliche Daten; der gesamte Prozess benötigt mehr RAM. Keine Performance-Assertion gegen fremde Hardware. Insg. wenige bis einige Dutzend Sekunden je nach Hardware. Kein Godot nötig.
- [T03](../docs/development/evaluation/T03_DETERMINISM.md)
- [T04](../docs/development/evaluation/T04_NAVIGATION.md)
- [Rohprotokolle](results/).

## Phase 00.3.3: T05 / T06

Im Repo-Hauptverzeichnis (.NET 10 SDK, lokale TCP-Socket- und Prozessrechte, kein Godot erforderlich). PowerShell-Skript vorbereitet, nicht unter Windows ausgeführt:
```powershell
.\scripts\test-phase-0033.ps1
```

Alternativ Einzelbefehle:
```powershell
dotnet restore experiments/T05.Mod/T05.Mod.csproj --locked-mode -m:1
dotnet build experiments/T05.Mod/T05.Mod.csproj -c Release --no-restore -m:1
dotnet restore experiments/T05.Rules/T05.Rules.csproj --locked-mode -m:1
dotnet build experiments/T05.Rules/T05.Rules.csproj -c Release --no-restore -m:1
dotnet experiments/T05.Rules/bin/Release/net10.0/T05.Rules.dll experiments/T05.Mod/bin/Release/net10.0/T05.Mod.dll artifacts/T05
dotnet experiments/T05.Rules/bin/Release/net10.0/T05.Rules.dll --verify experiments/T05.Mod/bin/Release/net10.0/T05.Mod.dll artifacts/T05/replay.json
dotnet experiments/T05.Rules/bin/Release/net10.0/T05.Rules.dll --extract artifacts/T05/replay.json artifacts/T05/extracted-rules.json
dotnet restore experiments/T06.Network/T06.Network.csproj --locked-mode -m:1
dotnet build experiments/T06.Network/T06.Network.csproj -c Release --no-restore -m:1
dotnet experiments/T06.Network/bin/Release/net10.0/T06.Network.dll artifacts/T06
dotnet experiments/T06.Network/bin/Release/net10.0/T06.Network.dll --verify-replay artifacts/T06/network-replay.json
```
Nur die **selbst gebaute, vertrauenswürdige** T05.Mod-DLL aus diesem Repo verwenden; CLI vertraut dem explizit lokal gewählten DLL-Pfad, niemals Pfaden aus Saves. T05_PASS, MOD_REPLAY_PASS und EXTRACT_PASS erwartet, Fehler-Ablehnungen sind absichtliche Negativtests. Effective-Rules-Hash A9C48C65F4459949777790D5FA850D812F1DAAC259846D7F079E392BD86507B2. State-/Mod-Hash hängt von exakten DLL-Bytes ab. JSON Schema in T05.Rules/Schema/ für Editor-Nutzung; Runtime prüft unabhängig. Erzeugte Dateien überschreiben gleichnamige Dateien im angegebenen Ausgabeordner.

T06 startet je 8 Kindprozesse über echte TCP-Loopback-Sockets, mehrere getrennte Sessions (34 Kindprozesse insgesamt, nicht gleichzeitig); kein externer Server, Internet/Steam/Auth nicht implementiert, diesen Probe nie öffentlich betreiben. Laufzeit je CPU/Startup einige bis mehrere Dutzend Sekunden. T06_PASS und NETWORK_REPLAY_PASS mit DB0DA153394F61899AF6E5677C68584293D458815E4ACD197BD3295687BEFE46 erwartet. DESYNC_DETECTED ist ein absichtlicher erfolgreicher Diagnosetest. Delay/Drop künstlich auf App-Ebene oder virtuell, keine echte IP-Paketverlustmessung. Zeitmesswerte variieren.

- [T05-Evaluation](../docs/development/evaluation/T05_RULES_MODDING.md)
- [T06-Evaluation](../docs/development/evaluation/T06_NETWORK.md)
- [T05 fixtures](fixtures/T05/) and [T06 fixtures](fixtures/T06/)
- [Actual logs](results/).

## Phase 00.3.4: T07 / T08

**Grafischer Prototyp** (kein Spiel): [Rendering Lab – Start und Bedienung](T07.Rendering/README.md). Godot 4.8 .NET + .NET SDK, unter Windows im Repo-Ordner:

```powershell
.\scripts\start-rendering-lab.ps1 -GodotExe "C:\Tools\Godot\Godot_v4.8-stable_mono_win64_console.exe"
```

Pfad anpassen, Windows-Skript vorbereitet, nicht unter Windows ausgeführt. Alternative Godot Project Manager T07.Rendering/project.godot importieren, Build + F5. GPU-/GUI-Test auf Nutzerrechner notwendig; Linux-Headless prüft nur Code/Resourcepfade.

**Neue vollständige Prozessregression** (PowerShell oder direkt .NET; kein Godot nötig für CLI-Teile):

```powershell
.\scripts\test-phase-0034.ps1 -GodotExe "C:\Tools\Godot\Godot_v4.8-stable_mono_win64_console.exe" -Benchmark
# Ohne Godot: T01/T07 Godot-Tests explizit übersprungen (nicht als bestanden).
.\scripts\test-phase-0034.ps1 -Configuration Debug -Suite all
```

Direkt unter Windows oder Linux im Repo-Hauptverzeichnis:
```text
dotnet restore experiments/T08.Harness/T08.Harness.csproj --locked-mode -m:1
dotnet build experiments/T08.Harness/T08.Harness.csproj -c Release --no-restore -m:1
dotnet experiments/T08.Harness/bin/Release/net10.0/T08.Harness.dll --suite all --config Release --out artifacts/T08/release
dotnet experiments/T08.Harness/bin/Release/net10.0/T08.Harness.dll --model
dotnet experiments/T08.Harness/bin/Release/net10.0/T08.Harness.dll --benchmark artifacts/T08/benchmark
```

Optional `--godot <absoluter Pfad zur .NET-Engine>` zum Suite-Befehl, `--suite render` nur neue Model-/Godot-/Runner-Tests. Für Debug den Harness selbst in Debug bauen und `--config Debug` (Godot immer Debug). Empfohlen je Lauf frisches Ausgabeverzeichnis; vorhandene gleichnamige Dateien überschreiben sich. Bei vollständigem Godot-Suite-Lauf 42 passed/0 failed/0 skipped (inkl. Restore/Build/Import); ohne Engine zwei explizite Skip-Einträge. JSON + JUnit XML und Logs in output. Negativselftest (fehlender Marker/Fremdexit/Timeout) und T03/T06 Desync sowie historisch erwarteter Friflo-after Fehler sind beabsichtigte Checks. Exit ungleich null bei gescheitertem Test; kein Timing-Gate. Reale CI-/Windows-Ausführung offen.

Benchmark in Release in separatem Prozess, 18 Fälle × 300 Messungen, 90 Warmup je Fall, 4096² synthetische Welt, 1k/10k/50k, scan/chunks/aggregate/Cluster. JSON und CSV, Statehash, allokationen und RAM-Snapshot; keine GPU/FPS-Nachweise. [T07](../docs/development/evaluation/T07_RENDERING.md), [T08](../docs/development/evaluation/T08_TEST_BENCHMARKS.md), [CI-Plan](../docs/development/CI_PLAN.md).

## T09 – Build, Distribution, Lizenz

[Ausführliche Anleitung](../docs/development/release/BUILD_AND_DISTRIBUTION.md) · [Bericht](../docs/development/evaluation/T09_BUILD_DISTRIBUTION.md). Neues dependency-freies CLI-Projekt T09.Release (dotnet restore --locked-mode, dotnet build -c Release). Befehle: selftest, audit, export, verify, source. Enthält echte Windows-/Linux-Exportpresets; SDK/Engine-Version exakt, Mono-Templates erforderlich. Empfänger des Rendering-Lab-Binary-ZIPs benötigt keinen Editor/SDK; Windows-Ausführung des konkreten Pakets noch ausstehend.

## Stand 00.4 / v0.0.6

Alle Experimente bleiben Referenz; keine Produktionsprojekte in experiments. Windows-Run des v0.0.5 Binary bestätigt, Code-Lizenz Apache-2.0 (siehe Root). Kein neuer Rendering-Export in dieser Spezifikationsiteration. Ab 01 produktive Tests getrennt. [Spezifikation](../docs/specification/README.md).
