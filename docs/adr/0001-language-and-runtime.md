# ADR 0001 – C#/.NET 10 und Godot .NET

Datum: 18.12.2026 · Status: als technische Basis akzeptiert (Nutzerfreigabe 18.12.2026 in v0.0.2), Linux-Spike bestanden; Windows-/Export-Verifikation offen.

Kontext: REQ-PROJ-003/005/006, REQ-SIM-005, REQ-GFX-001/002. Core ohne Godot, später optional Steam.

Entscheidung: C# 14, net10.0, SDK 10.0.405 (latestPatch, keine Preview), Godot 4.8 .NET und Godot.NET.Sdk 4.8.0. Standard-JIT; Core net10.0, keine Godot-Typen oder Node-Abhängigkeiten. Windows x64 offiziell, Headless-Tests auch Linux. Engine/SDK/Package-Versionen dokumentieren und bewusst patchen.

Grund: passender LTS- und Godot-Support, .NET-Integration praktisch demonstriert; MonoGame/Raylib bieten weniger fertige UI-/Editor-Werkzeuge, native Sprachen höhere Kosten für dynamisches C#-Modding. MIT-Engine passt zum Open-Source-Ziel, Projektlizenz offen.

Belege/Alternativen/Risiken: [T01-Evaluierung](../development/evaluation/T01_RUNTIME_AND_GODOT.md). Headless .NET CLI/Godot und gleicher Hash inkl. Arch; Windows CLI Cross-Publish ja, Windows Run, tatsächliches Windows-Game-Export/Rendering nein. Keine Performancegarantie. Projektinhaber hat zugestimmt, Tests/Gates wie dokumentiert offen.

**Update 00.4:** v0.0.5 Windows-x64-Rendering-Lab Export statisch geprüft und Start vom Nutzer bestätigt. Andere produktive / plattformübergreifende Gates bleiben offen.
