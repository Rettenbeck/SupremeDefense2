# Technische Experimente – Phase 00.3.1

Keine Produktionsengine, keine Spielmechaniken oder finale API. Diese Projekte sind reproduzierbare Prüfungen für T01 und T02, später ggf. Referenz/Regression, nicht blind ins Produkt übernehmen. Quelle und Messprotokolle sind versioniert; SDK, Build-Caches, heruntergeladene NuGet-Pakete und Binärartefakte werden nicht ausgeliefert.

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
