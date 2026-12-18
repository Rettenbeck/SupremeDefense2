# Messumgebung und Protokolle

18.12.2026, Linux x64 Debian 13, Kernel 6.18.64, .NET SDK 10.0.405, MSBuild 18.9.25, .NET Runtime 10.0.16, Godot 4.8 stable mono official 6b1d9928d. 9 logische CPUs aus Runtime. CPU-Modell/RAM-Limits nicht zuverlässig verfügbar. Geteilte Testumgebung: keine stabilen Hardware- oder Lastgarantien. Release-JIT für ECS, Debug Godot, kein Renderer/GPU im Headless-Test.

SDK Linux x64 aus Microsoft Release-Metadata URL: https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-linux-x64.tar.gz, SHA-512 erfolgreich verifiziert (04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5).
Godot ZIP Linux x64 aus offiziellem 4.8-stable GitHub Release: https://github.com/godotengine/godot-builds/releases/tag/4.8-stable, Asset-Digest SHA-256 f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324 erfolgreich verifiziert.

T01-runtime.txt = tatsächliche Build-/Run-Ausgabe (lokale Workspace-Pfade). T02-run-1/2/3.txt = Rohmessläufe nach finaler Statuswechsel-/Query-Cache-Korrektur. T02-mod.txt = separate DLL-Ladeprüfungen, vor dieser reinen Benchmarkkorrektur ausgeführt. Windows Run/PowerShell-Ausführung/Windows-Godot-Export nicht getestet. Native Flecs-Allocation und Gesamt-RAM nicht gemessen. Keine Produktionsengine.

v0.0.2 T03/T04: gleiche SDK-/Runtime-Installation und Linux-x64-Umgebung, Release, keine Grafik oder Netzkommunikation. T03-run.txt = eine abgeschlossene 600-Tick-Hashkette und 10k-Step-Pilot; T03-replay-process.txt = neuer Prozess gegen erzeugtes Replay. T04-run-1/2/3.txt = finale drei Prozesse inklusive A*-Referenz und Range-/Nearest-Oracle. Ausgabe aus tatsächlichen Runs; zeitliche Schwankungen normal. Pure Arraybytes aus Arraylängen (kein RSS). T03 managed Bytes nur aktueller Thread; Hash/Save nicht gemessen. Keine PowerShell-Ausführung auf Windows, keine plattformübergreifende Determinismusgarantie.
