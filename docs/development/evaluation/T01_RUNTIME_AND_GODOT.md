# T01 – Runtime und Godot

**Stand 18.12.2026 · Phase 00.3.1 · Empfehlung unter praktischer Windows-Validierung.** Anforderungen REQ-PROJ-003/005/006, REQ-SIM-005, REQ-GFX-001/002, REQ-TEST-001. Kein Gameplay-Code.

## Recherche (offizielle Quellen, geprüft am 18.12.2026)

- [Microsoft .NET Support Policy](https://dotnet.microsoft.com/en-us/platform/support/policy): .NET 10 LTS bis 14.11.2028, Runtime 10.0.16 (08.12.2026). Daneben .NET 11 STS; kein Grund, für SD2 die neuere Major-Version zu wählen.
- [Microsoft Download .NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0): SDK 10.0.405, C# 14 und Runtime 10.0.16. SDK und Runtime unterscheiden. Versionen in diesem Spike exakt belegt; global.json gibt 10.0.405 vor und erlaubt spätere Patchversion innerhalb der SDK-Featureband; Prereleases ausgeschlossen. Sicherheitsupdates nicht langfristig blockieren.
- [Godot 4.8-stable Archiv](https://godotengine.org/download/archive/4.8-stable/), [Windows Download](https://godotengine.org/download/windows/), [C# Basics](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html), [Godot 4.8 scripting languages](https://docs.godotengine.org/en/4.8/getting_started/step_by_step/scripting_languages.html): 4.8 stable 10.12.2026; separate .NET-Edition, mind. .NET 10, separate x64 SDK-Installation, Desktop-Export. VS Code unterstützt, C#-Web-Export nicht unterstützt; für Windows x64 irrelevant.
- [Godot.NET.Sdk 4.8.0](https://www.nuget.org/packages/Godot.NET.Sdk/4.8.0): genau passende MSBuild SDK-Version.
- [Godot License](https://godotengine.org/license/), [Complying with Licenses](https://docs.godotengine.org/en/stable/about/complying_with_licenses.html): MIT für Engine; eigene Projektlizenz unabhängig. Bei Distribution erforderliche Lizenz-/Copyright- und Third-Party-Notices aufnehmen; nicht mit Lizenzentscheidung für SD2 verwechseln.
- [MultiMeshInstance2D](https://docs.godotengine.org/en/4.8/classes/class_multimeshinstance2d.html), [MultiMesh](https://docs.godotengine.org/en/4.8/tutorials/performance/using_multimesh.html): 2D-Instancing und räumlich partitionierte Batches sind geeignete Kandidaten; die Performance-Anleitung markiert Teile als noch nicht für 4.8 aktualisiert. Kein Leistungsnachweis.
- [Godot CLI Export](https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html): automatisierte Exporte mit Editor, passendem Exportpreset und .NET-Exporttemplates möglich.

## Alternativen und Passung

| Technologie | Vorteile | Nachteile für SD2 |
|---|---|---|
| C# / .NET 10 + Godot 4.8 .NET | eigenständige Simulation und standardisierte .NET-Bibliotheken, UI/Audio/2D/3D/Editor als fertige Werkzeuge, permissive Lizenz | Engine-Interop/GC beachten; Rendering-Auslastung messen, passende Exporttemplates; C#-Support nicht alle Plattformen |
| C# + [MonoGame](https://docs.monogame.net/articles/index.html) | Open Source, code-first .NET-Framework, Kontrolle | UI, Scene Editor, Tooling und Renderer stärker selbst entwickeln; Alternative bleibt durch Core-Trennung realistisch |
| C# + [Raylib-cs](https://github.com/raylib-cs/raylib-cs) | schlanker Code-first Renderer, .NET 10 unterstützt laut Projekt | native Bindings, mehr GUI/Asset-/Toolarbeit; Projekt bezeichnet sich als passiv gepflegt |
| Unity | umfassendes Editor-/Rendering-Ökosystem | zusätzliche kommerzielle Plattformabhängigkeit und Integrationstest, Nutzen gegenüber Godot für unsere unabhängige Simulation gering; konkrete Unity-Lizenz/Version nicht evaluiert |
| C++ oder Rust | native Kontrolle, ggf. attraktive Performancelösung | mehr Aufwand insbesondere für dynamische C#-Mods, Daten-/Editorintegration, Speicher-/Interop-Themen; keine Evidenz, dass wir native Sim benötigen |
| GDScript | eng mit Godot verbunden | Core würde an Frontend/Runtime gekoppelt, weniger passend zu C#-Modding und headless .NET-Harness |

## Spike, tatsächlich ausgeführt

Quellcode [experiments/T01.Runtime](../../../experiments/T01.Runtime/README.md).
- Linux x64, Debian 13, SDK 10.0.405/Runtime 10.0.16, Godot 4.8 stable mono official 6b1d9928d. SDK-Archiv SHA-512 gegen offizielle Release-Metadaten und Godot-Archiv SHA-256 gegen GitHub-Release-Asset verifiziert; keine SDK-Binaries im Repo.
- ProbeCore ist eine unabhängige net10.0-Assembly ohne Godot-Referenz, mit eingebettetem JSON. Zwei unabhängige Hosts (standard .NET CLI, Godot-.NET-Scene) berechnen dieselbe einfache Integer-Sequenz und SHA-256. Zusätzlich nutzt eine zweite Berechnung in ProbeCore Arch 3.2.0 über einen kleinen Query; gleiches Ergebnis bestätigt den transitive Assembly-/ECS-Integrationsweg auch in Godot.
- CLI Release und Godot Debug erfolgreich gebaut, Godot Editor importiert und Scene headless gestartet. Der erwartete Hash lautet D3C61576D53F025E4CB8050B2691D999BF94B6DB93611A2278BF3CA9DF6E1CA3. Logs in [T01-runtime.txt](../../../experiments/results/T01-runtime.txt).
- CLI-Publish für win-x64 (framework-dependent) auf Linux erzeugt PE32+ x86-64 Console-EXE. Keine Laufzeitprüfung unter Windows; kein Godot-Windows-Export, da Exporttemplates (~1,18 GB Download) nicht installiert. Kein Grafikausgabe-/GPU-Test.

Bestanden ist die konkrete Core-/Godot-Interop inkl. Arch, nicht die Spielengine oder ein echter Determinismus-, Performance-, Save-/Replay- oder Windows-Release-Nachweis. Toolchain/Package-Caches bleiben außerhalb des Release.

## Empfehlung und Integration

C# 14 + net10.0, SDK 10.0.405 (Patch-Rollforward), Godot 4.8 .NET / Godot.NET.Sdk 4.8.0 (passende Version von Editor/Templates). Ziel Windows x64, headless .NET-Tests auch auf Linux. Beim nächsten Release SDK-/Engine-/Security-Updates bewusst bewerten.

Simulation als class library, keine using Godot / Godot.Vector* / Node / Godot-Physics im autoritativen State. Godot hostet Session-Tickdriver und liest Render-/UI-Views, schreibt nur über Commands. Headless CLI/Server direkt über dieselbe Library, nicht Godot-Headless als Pflicht. Godot Rendering/APIs auf geeigneten Thread, keine GPU- oder Engine-Physik-Ergebnisse ins Gameplay zurück. Interpolation/culling/instancing (Batch je Chunk/Typ), UI-Controls/Inspector unabhängig von SimState. GL Compatibility als einfacher Probe-Renderer, nicht endgültige Grafikentscheidung; später Forward+/Compute nach Hardware/Fluid-Experiment prüfen.

NuGet-Paket- und SDK-Versionen pinnen, Release-Export mit passenden Templates und Third-Party-Notices; separate Windows-Startanleitung. Erst tatsächlicher Windows x64 Run inkl. Godot-Export/Packaging kann Gate schließen. Desktop mit normalem JIT/dynamischem Assembly Loading bevorzugen; NativeAOT/trimming nicht vor Modding-Spike erzwingen. Steam optionaler Transport/Distribution-Layer, kein Core-Verweis.

Status: Empfehlung durch Headless-Linux-Spike belegt und in v0.0.2 vom Nutzer bestätigt; Windows-/Renderer-Verifikation bleibt offen. Siehe [ADR 0001](../../adr/0001-language-and-runtime.md).
