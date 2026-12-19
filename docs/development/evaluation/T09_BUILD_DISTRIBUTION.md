# T09 – Build, Distribution und Lizenz (v0.0.5)

## Ziele und Ergebnis

Letzter Evaluierungsspike vor 00.4, keine Produktionsengine. Ziel: einen reproduzierbaren Weg vom sauberen Git-Checkout zu einem separat startbaren technischen Demo-Paket und einem vollständigen Quellrepo nachweisen. Open Source und Steam als spätere Option; keine öffentliche Freigabe. [ADR 0009](../../adr/0009-build-distribution.md).

| Prüfung | Ergebnis |
|---|---|
| .NET SDK 10.0.405 / Godot 4.8 .NET / Mono-Templates | Downloads/Digests geprüft, Version gepinnt |
| T08 Release-Suite inkl. Godot | 42 passed, 0 failed, 0 skipped |
| Windows x64 Godot Release-Export | PE32+ AMD64, PCK, managed DLLs und .NET 10.0.16 self-contained; statische Prüfung |
| Linux x64 Godot Release-Export | ELF64 x86-64, PCK, managed DLLs, .NET 10.0.16; echte Headless-Ausführung |
| Pakettool | identisches ZIP bei identischen Inputs; geänderte/zusätzliche/fehlende Dateien, Case-Duplicate und Traversal abgelehnt |
| Lizenzinventar | 16 gelockte NuGet-Pakete, Godot- und .NET-Notices; kein vollständiger Compliance-Nachweis |
| Windows GUI | Nutzerbericht v0.0.4: intuitiver Zoom/LOD, 50k synthetische Gegner fast durchgängig 60 FPS; konkrete Export-Laufzeit v0.0.5 offen |

## Erkenntnisse

- Ein erster Godot-Export meldete Exitcode 0, obwohl ein Fehler zur fehlenden .sln auftrat; EXE/PCK ohne C#-Daten waren unbrauchbar als Erfolgsbeweis. Klassische .sln und explizite Payload-/Logprüfung korrigieren das.
- Normaler Debug/Release-Graph und Godot ExportRelease mit Target-RID unterscheiden sich. Vier separate Export-Lockfiles (Model/Frontend je win/linux-x64), gepinnte RuntimeFrameworkVersion 10.0.16 und locked restore verhindern unbemerkte Änderungen; normale Lockfiles bleiben unverändert.
- ZIP-Manifeste speichern Dateigrößen/SHA-256 sowie Build-Commit, Ziel, Version und Toolchain. Keine Signatur/Authentizitätsgarantie, kein Versprechen bitidentischer neu kompilierter Builds. Source-ZIP enthält vollständigen Git-Clone einschließlich Historie und Tag, keine Build-Caches oder Dependency-Binaries. Release-Build-Commit kann dem Dokumentations-/Release-Tag vorausgehen, ohne dass Code geändert wird.
- Selbstenthaltener Export entfernt SDK-/Editor-Bedarf beim Empfänger. Kompatibles OS/GPU/Treiber und ggf. OS-Runtimevoraussetzungen bleiben.
- Keine automatische Weitergabe fremder DLLs/Steam-SDK, kein AppID. Apache-2.0 als Vorschlag, MIT/MPL/GPL Alternativen. Nutzer entscheidet konkrete Lizenz, Assetstrategie und öffentliche Veröffentlichung. Friflo LGPL-Transitive nur im ECS-Vergleich, nicht der geplanten Produktionsbasis; vollständige Auditierung bei öffentlicher Distribution erforderlich.

## Belege und Reproduktion

[Build & Distribution](../release/BUILD_AND_DISTRIBUTION.md), [Lizenz](../release/LICENSING.md), [Steam](../release/STEAM.md).
[Archive-Selftest](../../../experiments/results/T09-archive-selftest.txt), [Regression](../../../experiments/results/T09-regression.txt), [JSON](../../../experiments/results/T09-regression-report.json), [JUnit](../../../experiments/results/T09-regression-report.xml), [NuGet-Inventar](../../../experiments/results/T09-dependency-audit.json).
Linux Host, keine GPU/Windows-Laufzeit; [Umgebung](../../../experiments/results/ENVIRONMENT.md). Nutzerbericht ist informelle Beobachtung, ohne Hardware-/Messprotokoll. Kein Gameplay-/Netzwerk-/integrierter Leistungsnachweis.

## Nächster Schritt
00.4 technische Spezifikation mit konsolidierten ADRs und priorisierten Akzeptanzkriterien, insbesondere den offen gebliebenen Navigation-/Netzwerk-/Mod-/Performance-Gates. T09 Windows-Paket vom Nutzer testen; Lizenzentscheidung separat, CI/Signing/Steam später.
