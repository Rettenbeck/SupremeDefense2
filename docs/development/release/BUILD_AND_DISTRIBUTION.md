# Build und Distribution (T09)

## Rendering Lab privat testen
Windows x64 ZIP vollständig entpacken; Doppelklick auf SD2.RenderingLab.exe. PCK und data_T07.Rendering_windows_x86_64 im gleichen Ordner belassen. Integrierte .NET 10.0.16-Runtime, Godot Editor/.NET SDK beim Empfänger nicht erforderlich; Betriebssystem-/GPU-/Treiber-/OS-Laufzeitvoraussetzungen bleiben. Keine Installer, kein Steam/Account; keine Signatur, SmartScreen darf warnen. Nicht pauschal Sicherheitsfunktionen deaktivieren. Dieses Paket ist ein privater Test, keine öffentliche Freigabe.

Optional PowerShell am extrahierten Pfad:
```powershell
.\SD2.RenderingLab.console.exe --headless --quit-after 600 -- --smoke
```
Erwartet drei GODOT_RENDER_PASS und T07_GODOT_PASS. GUI: Zoom, Pause, Auswahl, 1k/10k/50k wie v0.0.4. Bei Problemen Log, Windows-/GPU-Modell und Einstellungen nennen.

## Erstellen aus einem Git-Checkout
Benötigt SDK exakt 10.0.405 (für Release; Entwickler global.json Patchfeatureband), Godot 4.8 .NET official plus **passende Mono-Export-Templates**, Git, NuGet-Paketzugriff. Godot ExportTemplate Manager installieren; Windows x86_64 Release und Console bzw. Linux x86_64 Release. Engineversion im Runner überprüft. Kein Wine und kein Windows-Host für Cross-Build nötig, echter Windows-Sichttest trotzdem erforderlich.

Im Repo-Hauptverzeichnis. Ausgabepfade unter ignorierten artifacts/ oder außerhalb Checkout, pro Lauf neues Verzeichnis; saubere Git-Arbeitskopie erforderlich. Bei abweichendem NuGet-Cache NUGET_PACKAGES auf tatsächlichen Pfad setzen. 
```powershell
dotnet restore experiments/T09.Release/T09.Release.csproj --locked-mode -m:1
dotnet build experiments/T09.Release/T09.Release.csproj -c Release --no-restore -m:1
$tool = "experiments/T09.Release/bin/Release/net10.0/T09.Release.dll"
dotnet $tool selftest artifacts/T09/selftest-local
dotnet $tool export win-x64 "C:\Tools\Godot\Godot_v4.8-stable_mono_win64_console.exe" artifacts/T09/win-local
dotnet $tool verify artifacts/T09/win-local/SupremeDefense2-RenderingLab-v0.0.6-win-x64.zip
dotnet $tool source v0.0.6 artifacts/T09/source-local
```
Linux mit Linux-Godot-Editorpfad und export linux-x64 für unabhängigen Headless-Export. Optional audit artifacts/T09/nuget-audit.json nach Locked Restore der anderen Projekte. Repo-Source-ZIP enthält vollständigen Git-Checkout inklusive Tags/Historie, aber keine Buildartefakte/SDK/Remote. Das Release-Manifest an ZIP-Wurzel liegt **außerhalb** von SupremeDefense2, so bleibt Git sauber.

## Ablauf und Gates
1. Clean Tag/Commit, Toolchain-Verifikation. SDK/Godot-/Template-Checksummen aus offizieller Quelle, auch NuGet-Lockfiles. Der Runner prüft SDK-/Godot-Engineversion, nicht die Herkunft bereits installierter Templates: Anwender/CI verifiziert deren SHA vor Installation.
2. C#-Projekt-Solution für Godot vorhanden. ExportRelease besitzt pro RID eigene packages.export.<rid>.lock.json auch im RenderModel. Keine Veränderung der normalen Debug-/Release-Locks. RuntimeFrameworkVersion 10.0.16 im Export. Locked Restore mit MSBuild RuntimeIdentifier als Property (nicht nur dotnet restore -r); Projekt-Setup erzwingt LockMode für ExportRelease mit RID. Godot exportiert selbst mittels dotnet publish.
3. Headless import, Release-Export per Preset. Exit != 0 oder ERROR-Log -> Fail, selbst wenn Editor 0 zurückgibt. Nach Export Git sauber, EXE PE32+/AMD64 oder ELF64 x86-64, GDPC-PCK, C#-Assemblies und native Runtime-Dateien, net10.0 includedFrameworks .NETCore.App 10.0.16, eigene Code-Lizenz (LICENSES/SD2/LICENSE und LICENSE-SCOPE.md), Drittanbieter-Lizenztexte und Anleitung.
4. Sortierte ZIP-Dateien, normalisierte UTC-Archivzeit, Release-Manifest (Version, Commit, Ziel, SDK, Engine, Runtime, Umfang, SHA-256 und Größe jedes enthaltenen Payload-Files). Verifikation aller Dateinamen, Größen und Hashes, fehlerhafte Archive werden nicht ausgeliefert. Keine automatische Extraktion fremder Archive, kein Authentizitätsnachweis oder signierter Build. Same-input deterministisches ZIP nicht gleich bitidentisch neu kompilierter Export; Buildpfad/Godot-Toolchain/Runtimes können Bytes ändern. Git Repository-Metadaten/Packfiles können beim erneuten Clone abweichen; Quellen identische Revision.
5. Tests/Artefakte: T08 volle Regression, T09 Package-Negativtests, realen Linux Headless-Export aus entpacktem Archiv ohne SDK im PATH prüfen; Win64-Cross-Build statisch validieren, tatsächlicher Run vom Projektinhaber. Release-Notizen und Source-Packaging-Korrekturen getrennt von Rendering-Build-Commit; Repo bewahrt genauen Commit im Manifest.
6. Später: CI-Matrix (Windows/Linux), eigener manueller Windows GUI-E2E-Gate, optional signiert, Distribution/Steam-Payload erst nach Nutzerfreigabe und Rechteprüfung. Release ist nicht Produktready, bis alle Muss-Gates bestanden sind.

Quellen: https://docs.godotengine.org/en/stable/tutorials/export/exporting_for_windows.html · https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html · https://learn.microsoft.com/dotnet/core/deploying/ · https://godotengine.org/license/

**Stand v0.0.6:** Nutzer bestätigte v0.0.5 Windows-Start. Das obige Kommando beschreibt einen möglichen Neu-Export aus v0.0.6 (nicht mitgeliefert oder für diese Dokuiteration ausgeführt); für Nutzer genügt der vorherige v0.0.5 Binary-Stand. Quellarchiv neu; Apache-2.0 für Programmcode, Release-Tool kopiert und prüft Code-Lizenzdateien, ursprüngliche Drittanbieter-Notices unverändert.

## Produktive Headless Foundation ab v0.1.0 (Phase 01.1)

Dieses Paket enthält bewusst weder Godot noch Gameplay. Als Windows x64 ZIP vollständig entpacken und `Run Demo.cmd` doppelklicken oder in PowerShell ` .\SD2.Headless.exe --demo` ausführen. Erwartet: `SD2_FOUNDATION_PASS`, Exit code 0. Kein installiertes .NET SDK und kein Godot notwendig; OS-Voraussetzungen bleiben, nicht signiert. `--help`, `--version`, `--demo --seed 123` werden unterstützt. Das alte Rendering-Lab bleibt ein getrenntes Experiment.

Erstellen ohne Godot aus sauberem Git-Checkout (SDK 10.0.405, Runtime 10.0.16, NuGet-Zugang, RID-Lockfiles; pro Paket frisches Ausgabeverzeichnis):

```powershell
dotnet restore experiments/T09.Release/T09.Release.csproj --locked-mode -m:1
dotnet build experiments/T09.Release/T09.Release.csproj -c Release --no-restore -m:1
$tool = "experiments/T09.Release/bin/Release/net10.0/T09.Release.dll"
dotnet $tool headless win-x64 artifacts/headless-win-local
dotnet $tool verify artifacts/headless-win-local/SupremeDefense2-Headless-v0.1.0-win-x64.zip
dotnet $tool headless linux-x64 artifacts/headless-linux-local
dotnet $tool verify artifacts/headless-linux-local/SupremeDefense2-Headless-v0.1.0-linux-x64.zip
dotnet $tool source v0.1.0 artifacts/source-local
```

Der Archive-Validator prüft zusätzlich PE/ELF x64, Core/Headless-Assemblies und .NET-Runtime-Konfiguration, keine Test-/Godot-Assemblies, eigene Lizenz und Runtime-Notices. Vollständige Quellen und Testdokumentation gehören in das Source-ZIP, nicht in das Runtime-ZIP. Windows-Run bleibt manuelles Gate, Linux-Smoke separat. Ergebnisse: [Phase 01.1](../implementation/PHASE_011_FOUNDATION.md).

**v0.1.1 / 01.2:** derselbe Headless-Releasepfad mit Version v0.1.1, separater Demo `--ecs` (Doppelklick Run Demo.cmd, erwartetes SD2_ECS_PASS), numerische `--demo` unverändert. Zusätzlich SD2.Simulation/Arch und fünf gelockte Transitive, zugehörige Lizenz-/Notice-/Herkunftstexte geprüft und kopiert. Nutzer bestätigte v0.1.0 Windows-Ausgabe; neue Windows-Praxisprüfung separat.

**v0.1.2 / 01.3:** gleicher Headless-Releasepfad mit Version v0.1.2; Run Demo.cmd startet `--sim`, erwartet SD2_SIM_PASS und Exit 0. Alternativ `--sim --seed 99`, alte `--ecs` und `--demo` unverändert. Kein neuer Runtime-Package-Graph. Nutzer bestätigte v0.1.1 Windows-CLI, v0.1.2 Windows separat.

**v0.1.3 / 01.4:** gleicher Headless-Releasepfad; Run Demo.cmd startet `--validate` (Verify + 1k/10k Benchmark). Erwartete Marker SD2_VERIFY_PASS, SD2_BENCH_PASS, SD2_PHASE01_PASS und Exit 0. SHA-256-Ketten fix, Laufzeiten/GC/Working Set nicht. `--verify`, `--chain [--seed 99] [--reverse]`, `--bench [--json] [--reverse]`; ältere Demos unverändert. Keine neuen NuGet-Abhängigkeiten; v0.1.2 Windows vom Nutzer exakt bestätigt, v0.1.3 offen.

**v0.2.0 / 02.1:** Run Demo.cmd startet --rules-demo, erwartet SD2_RULES_PASS/Exit 0. Produktionspaket enthält SD2.Rules.dll und RulesExamples/patch-a.json, patch-b.json; Defaults/Schema/Samplepatches eingebettet, exportierbar; alte --validate usw. verfügbar. Keine neuen NuGet-Pakete. [02.1](../implementation/PHASE_021_RULES.md).

**v0.2.1:** Run Demo.cmd startet --session-demo, erwartet SD2_SESSION_PASS/Exit 0. Paket enthält SD2.Session.dll und SessionExamples/session-patch.json (auch embedded); keine neue externe NuGet-Paketversion, --rules-demo und 01.x weiterhin verfügbar. [02.2](../implementation/PHASE_022_SESSION.md).

**v0.2.2:** Run Demo.cmd startet --snapshot-demo, erwartet SD2_SNAPSHOT_PASS/Exit 0. SD2.Persistence.dll im Paket. Optional --snapshot-demo save.json, --snapshot-check, --snapshot-extract-rules und --snapshot-resume. Windows v0.2.1 Nutzer bestätigt, v0.2.2 Nutzerabnahme offen. [02.3](../implementation/PHASE_023_SNAPSHOT.md).

**v0.2.3:** Run Demo.cmd startet --replay-demo, erwartet SD2_REPLAY_PASS/Exit 0. --replay-demo replay.json/--from-save suffix.json, --replay-check, --replay-chain und --replay-extract-rules. Windows v0.2.2 Nutzer bestätigt, v0.2.3 Abnahme offen. Github-Veröffentlichung direkt main per vereinbartem Workflow, ZIP weiterhin separat. [02.4](../implementation/PHASE_024_REPLAY.md).

**03.1:** T09 Befehl `client <win-x64|linux-x64> <Godot-exe> <new-dir>` nutzt SD2.Client statt T07.Rendering; getrennte Export-RID-Lockfiles, echte SD2-Assemblies und ECS-Notices, PCK/PE/ELF/Runtime/Hashprüfung. Historisches `export` bleibt Lab. Headless unterstützt `--client-chain`. [Bericht](../implementation/PHASE_031_CLIENT.md).
