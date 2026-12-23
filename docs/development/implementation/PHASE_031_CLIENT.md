# Phase 03.1 – Produktiver Godot-Client (v0.3.0)

23.12.2026. Nutzer hat 02.4 v0.2.3 vollständig unter Windows bestätigt (einschließlich korrektem Desync-Tick nach Manipulation). GitHub main Ausgangspunkt 8c8af47491b6ba69ab76dcf5631c8d781028c4aa, vollständiger Clone. Keine Änderung bisheriger Rules-/Save-/Replayformate, Simulation/StateHash oder Gameplay-Anforderungen.

## Scope / Gates

| Gate | Nachweis |
|---|---|
| G01 Produktionsanbindung | Neue SD2.Presentation und SD2.Client; ausschließlich produktive LocalSession und SimulationFrame; kein T07-Modell; Architekturtest. |
| G02 echte Darstellung | 1024 Generic-Mover, 18 initiale Tower/Deploy-Quellen, nach 3 erfolgreich ausgeführten Commands 1045 positioned Entities; vierter Command (450) InsufficientResources. Unpositionierte Player/Team/Waffen bleiben im ECS, werden nicht erfunden gerendert. |
| G03 Camera / LOD | Cursoranker mit Clamp, Overview, Pan, Zoom 0.146…–5× je Viewport; Center-Culling, Aggregate 128er Zellen bewegter Generic-Entities, Tower separat; stable ID pick; MultiMesh-API/Buffer in Godot Headless. |
| G04 deterministischer Client | 601 Tickgrenzen bytegleich: direkte SimulationMatch-Batches vs Session/Godot, inklusive commands, Wallet, Spawn/Children und Reject; 30/120 fixed-FPS Callback-Läufe. |
| G05 Distribution | Godot .NET 4.8 und SDK 10.0.405; Export-RID-Locks, keine neue externe Paketversion; Win-x64- und Linux-x64-Export mit T09. Windows-Visualisierung/Bedienung Nutzer-Gate. |

## Implementierung

SD2.Presentation referenziert SD2.Session; SD2.Client referenziert Presentation. Engineunabhängige Camera/VisualFrame/RenderPlanner auf System.Numerics.Vector2; Konvertierung Fixed6 -> float erst aus detached committed Frame. Adjacent boundary previous/current je stable ID und Definition; neue/fehlende/von Lücke betroffene Entities snap. Aktuell kein Teleport-Flag; später bei Gameplay. Keine Vererbung einer Position allein anhand Parent; Entities ohne Position nicht gezeichnet. Read-only Projection, kein ECS-Handle. Session besitzt Match, keine globalen Sim-Singletons. Reset erstellt neue Session, Auswahl gelöscht. Pause nutzt Session-Autorität, suppress Steps, Anzeige snap; bei Pause/Resume kein Backwards-Lerp bis nächste Grenze.

Godot _PhysicsProcess treibt genau einen Tick (30 TPS eingestellt), _Process interpoliert und rendert. Keine Wall-Time in der Simulation, keine ausgelassenen autoritativen Ticks bei Rendering. Bei Überlast ggf. langsamer als Echtzeit; kein paralleles Scheduling. Zwei MultiMeshes (Towers / andere positioned fixtures) mit generierten Geometry-Texturen, grow/shrink capacity, bulk 12-float buffer. Scan Center-Culling und 128er Aggregate; aggregierte Symbole haben keine Entity-ID. Auswahl über reale ID der nächsten sichtbaren Position innerhalb 12 px (stable tie), auch bei LOD; einfache read-only Kurzansicht, kein vollständiger Entity Inspector oder Multi-Selection. Alpha nur visuell. Karte 4096² ist Präsentationsfläche mit Gittern/Sektorlinien, kein autoritatives Terrain. Kein Pathing/Kollisionen/Waves/Damage/placement. Technische Fixtures: Seed 42, ein Team, ein Player, zwei Deploy Gates, 16 statische Türme mit Children, 16 Gruppen à 64 Generic-Mover. Bewegungen und Kosten in Rules-Patch. Bei Tick 30/180/300 verlustfreie Commands und erfolgreiche Spawn-Kaskade, Tick 450 wird wegen fehlender Ressourcen abgelehnt. Nach 600 Ticks (20 nominelle Sim-Sekunden) Stopp, damit Fixture-Bewegungen nicht unbegrenzt laufen; Restart setzt echten State neu auf. Keine Spieler-Commands über die UI in dieser Iteration.

## Reproduktion / Nutzung

Win-x64 Client-ZIP vollständig entpacken und `SD2.Client.exe` starten. Mausrad zoomt am Cursor (Grenzen können Ankerverschiebung bewirken), RMB/MMB ziehen; Overview ganze Fläche; Pause/Resume; Restart; Auto LOD/Individuals; LMB nächstgelegene tatsächliche ID. Seitenpanel zeigt ECS/positioned/visible/instances, Tick, FPS/CPU-Teilmesswerte, StateHash-Prefix und tatsächliche Wallet/Receipt. Keine GPU-Messgarantie; keine vollständige Plattformmatrix.

Im Client-Programmordner:

```powershell
.\SD2.Client.console.exe --headless --quit-after 600 -- --smoke
.\SD2.Client.console.exe --headless --fixed-fps 30 --quit-after 3000 -- --live-smoke
.\SD2.Client.console.exe --headless --fixed-fps 120 --quit-after 3000 -- --live-smoke
```

Separater Headless-Programmordner: `.\SD2.Headless.exe --client-chain`. Jede Ausgabe enthält 601 Zeilen `tick=hash` (0..600), gefolgt von:

```text
600=b171be5f025c42adab8da751daa8d6f3f2d39dd894f5d9b86a09afb643980002
chain_sha256=c16f68d2e188e727030977877bd59bd5c6813d2f5c53a84054e05fc10698ef12
SD2_CLIENT_CHAIN_PASS
```

Client-Smoke zusätzlich `SD2_CLIENT_RENDER_PASS tick=600 overview_instances=82 positioned=1045 final_hash=b171be5f025c42adab8da751daa8d6f3f2d39dd894f5d9b86a09afb643980002` und `SD2_CLIENT_SMOKE_PASS`. Callback-Tests enden mit SD2_CLIENT_LIVE_PASS (Anzahl gerenderter Frames hängt von Scheduler/Flags ab). Textketten [Reference](../../../experiments/results/PHASE-031/reference-Release.txt), [Godot Smoke](../../../experiments/results/PHASE-031/final-godot-smoke.txt), [Live 30](../../../experiments/results/PHASE-031/live-30.txt), [Live 120](../../../experiments/results/PHASE-031/live-120.txt).

## Messung und Grenzen

301/301 xUnit je Debug und Release (5 neue Fälle, bestehender Architekturtest erweitert), 0 warnings/errors. Godot 4.8.stable.mono.official.6b1d9928d, SDK 10.0.405, Linux x64; SDK/Editor/Templates erneut gegen bekannte SHA-Digests geprüft. Direct-Headless Debug/Release identisch; Godot editor --headless import, Debug-Szene --smoke und 30/120 --live-smoke alle 601 Grenzen exakt identisch. 600 bzw. 2398 Render-Callbacks in gemessenen Fixed-FPS-Läufen. Keine sichtbare GPU/GUI/Windows-Ausführung durch KI. Kein FPS-Versprechen: 1k Testmovement, Renderplanung/Upload CPU und vollständige Frame-Allokation; 10k/50k integrierte Last und Cullingindex später. Kein Gameplay, kein Mod-/Netz-UI, keine Replay-UI, keine Teleport-/Bounds-/Hysterese-/Thread-Safety-Garantie. Nächste 03.2 nach Nutzerabnahme (Selection/Inspector/Action Slots).

Historische Regression T08: 42/42, T09 Archive-Selftest/Projekt-Notice erfolgreich, 33 externe NuGet-Pakete im Audit (identische Versionen und NuGet ContentHash gegenüber 02.4). Drei Godot-NuGet-Archiv-Rohhashes unterscheiden sich: diesmal aus dem digestgeprüften offiziellen Editor-ZIP entnommene unsignierte Pakete vs zuvor signierte NuGet-Archive; alle locked ContentHashes unverändert. 119 Requirements unverändert (IDs/Status/Prioritäten), lokale Markdown-Links geprüft. Frühere Replay-/Snapshot-/Session-/Rules-/Verify-Demos bytegleich.

## Release-Gates

T09 getrennte Client- und Headless-Pakete für win-x64 und linux-x64: Client 228/227 Payload-Dateien, Headless 227/226. Alle vier Archive mit SHA-256-Manifest verifiziert; Windows PE/console wrapper/PCK/alle produktiven managed DLLs und gepinnter self-contained Runtime geprüft. Ein erster Godot-Export-Fehler im parallelen MSBuild-Restore (Godot erzeugte trotzdem EXE/PCK, T09 hat korrekt abgelehnt) wurde umgebungsseitig durch serielles MSBuild -m:1 behoben. Finaler Export ohne Fehler. Entpackter Linux-Client ohne DOTNET_ROOT/SDK im PATH: 601/601 Grenzen im schnellen Smoke sowie echtem Wallclock-Callback bei max-fps 60 (1187 Frames) exakt gleich. Entpackte Linux-Headless-EXE ebenfalls vollständige Referenzkette und alter Replay-Smoke identisch. Windows-GUI und Interaktion müssen vom Nutzer geprüft werden. ZIPs/Manifest und Paketlogs in Release-Nachweisen.
