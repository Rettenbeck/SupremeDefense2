# ADR 0009 – Reproduzierbare Release-Pipeline und optionale Plattformadapter
- Datum: 19.12.2026
- Status: **vorgeschlagen**; T09 Pipeline-Probe einschließlich Cross-Export. Konkrete Projektlizenz nicht freigegeben.
- Anforderungen: REQ-PROJ-002–006, REQ-SIM-005, REQ-TEST-001–002, REQ-MOD-004.

## Vorschlag
Windows x64 als erste Zielplattform; Godot .NET Release-Export mit selbst-enthaltener gepinnter .NET-Runtime. ZIP mit EXE, PCK, data_* und notices; kein Editor, SDK oder Installer für Empfänger. Saubere Git-Commits/Tags, separate Quellcode- und Binary-Artefakte, SDK/Engine/templates und RID-spezifische Lockfiles. Export-Log/Exit/PE/ELF/PCK/runtimeconfig/Payload-Prüfung; Bytehash jedes Payloadfiles und Build-Commit in Manifest, keine Signatur/byteidentischen Rebuilds versprochen. Eigenes .NET-Release-Tool dependency-frei; Windows-Ausführung vom Zielrechner testen. Source-ZIP mit sauberem Clone einschließlich Git-Historie, keine neue öffentliche Remote.

Godot MIT/Drittanbieter und .NET-Runtime-Notices aus mitgelieferten Lizenztexten. NuGet-Inventar der gelockten Pakete, weitere Pflichten vor Distribution prüfen. Apache-2.0 als Code-Lizenzkandidat, MIT/MPL/GPL Alternativen, **nur Nutzerentscheidung**; Assets und Beiträge separat. Keine öffentliche Lizenzfreigabe in v0.0.5. Steam separat über Plattform-/Netzwerkadapter, keine SteamAPI-Pflicht für LAN/Offline/Saves/Rules.

## Evidenz/Details
[T09-Bericht](../development/evaluation/T09_BUILD_DISTRIBUTION.md), [Build-Anleitung](../development/release/BUILD_AND_DISTRIBUTION.md), [Lizenzvergleich](../development/release/LICENSING.md), [Steam](../development/release/STEAM.md). Linux-Headless-Export, Windows-Cross-Payload, Nutzer-GUI-Feedback zu v0.0.4 sind verschiedene Evidenzstufen. Windows-Ausführung des exportierten Pakets, Code-Signatur, CI/Installer, Steam-SDK/Freigabe und endgültige Projektlizenz offen.

**Update 00.4 / v0.0.6:** Nutzer-Run v0.0.5 erfolgreich; Apache-2.0 für Code akzeptiert, siehe [ADR 0011](0011-project-code-license.md). Keine öffentliche Release-Freigabe; übrige frühere technische Gaps unverändert.
