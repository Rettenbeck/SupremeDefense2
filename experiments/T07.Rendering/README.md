# SD2 Rendering Lab (T07)

Technische Sichtprobe, **kein spielbarer Tower-Defense-Modus**. Alle Grafiken generiert aus einfachen eigenen Formen, keine Fremdassets. 4096² Weltkoordinaten, 16 synthetische Sektoren, vier Bahnen pro Sektor. Die orange/roten Agenten laufen deterministisch hin und her; türkisfarbene Gebäude, HQ-/Zielmarker und Wege sind reine Kulisse. Keine Kollision, Wegfindung, Waffen, Ressourcen oder Waves.

## Start auf Windows x64

Voraussetzung .NET 10 SDK (global.json) und **Godot 4.8 .NET**, nicht Standard-Godot. Konsolen-Executable aus der entpackten Godot-ZIP verwenden. Im Repo-Hauptverzeichnis:

```powershell
.\scripts\start-rendering-lab.ps1 -GodotExe "C:\Tools\Godot\Godot_v4.8-stable_mono_win64_console.exe"
```

Alternativ im Godot Project Manager diese project.godot importieren, Build, F5. Das Skript führt Locked Restore, Debug-Build, Headless-Import und anschließend den grafischen Projektstart aus. Auf Linux wurde Build/Import/Headless-Smoketest ausgeführt, nicht der Windows-/GUI-Start. Kein fertiger Windows-Export.

## Bedienung und vorgeschlagener Praxistest

- Startet mit 10.000 bewegten Demo-Gegnern und Gesamtübersicht.
- Mausrad: kontinuierlicher Zoom um Mausposition (an Kartenrand begrenzt); rechte/mittlere Maustaste ziehen: Pan. Overview: gesamte 4096² Karte.
- Links auf eine sichtbare Position klicken: nächstgelegene echte Agent-ID innerhalb 12 Bildschirmpixeln, markierter Agent und Position rechts. Kein Gameplay-Command, keine Mehrfachauswahl. In Aggregate-LOD ist der Gruppenmittelpunkt nicht zwingend eine exakte Agentposition.
- Anzahl: 1.000, 10.000, 50.000 (Reset + Tick 0); keine Spiel-Obergrenze. Pause/Resume stoppt die synthetischen Ticks.
- Auto LOD: Tactical / Symbols / Aggregate; bei voller Karte immer Aggregate. All visible agents erzwingt jeweils ein Symbol pro sichtbaren Agenten. Auswahl und Culling verwenden immer die echten interpolierten Positionen.
- Bulk buffer / Per instance: zwei Wege, MultiMesh-Daten zu aktualisieren. Bufferkapazität in Zweierpotenzen (bis Agentzahl), Shrink bei <= 1/4. Beide sind ein MultiMesh, nicht Node pro Agent.
- Rechts: sichtbare Agenten, tatsächlich geplante Instanzen, Kandidaten, Kapazität, Tick, Zoom, FPS, Framezeitmittel der letzten bis 120 Frames, letzter CPU-Step+Index, Plan, CPU-Submission, Draw Calls des ganzen vorherigen Frames (inkl. Karte/UI, kein GPU-Timing).
- Vergleich: Overview in Auto LOD und All visible agents; bei 10k auf 2× heranzoomen, Karte verschieben, Pause/Resume, dann 50k ausprobieren; Werte auf eigener Hardware notieren. Bei FPS-Vergleich Grafikmodus, VSync, Auflösung und GPU/Treiber angeben. Zahlen springen mit Ansicht und Last; kein Benchmark aus Einzelwerten ableiten.

## Headless-Smoke

```powershell
dotnet restore experiments/T07.Rendering/T07.Rendering.csproj --locked-mode -m:1
dotnet build experiments/T07.Rendering/T07.Rendering.csproj -c Debug --no-restore -m:1
godot --headless --path experiments/T07.Rendering --editor --import
godot --headless --path experiments/T07.Rendering --quit-after 600 -- --smoke
```

T07_GODOT_PASS und 3 GODOT_RENDER_PASS erwartet. Headless bedeutet Dummy-Backend: Engine lädt Szene und durchläuft C#-Code/Resource-API, keine GPU-Ausgabe, keine echten Draw Calls/FPS, keine nachgewiesene visuelle Qualität. Headless-Beweis ersetzt keinen grafischen Test. CPU-Check unabhängig über T08.Harness --model / --benchmark.
