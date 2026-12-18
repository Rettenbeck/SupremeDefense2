# ADR 0002 – ECS Storage

Datum: 18.12.2026 · Status: vorgeschlagen nach Vergleich; kein endgültiger Produktions-Commit.

Kontext: REQ-ECS-001–005, REQ-SIM-001–006, REQ-MOD-001–004, REQ-PERF-001, REQ-SAVE-001/002.

Entscheidungsvorschlag: Arch 3.2.0 als Storage/Query-Engine, SD2-eigene persistente semantische IDs, explizite Parent-/Owner-Komponenten und Lifecycle, kanonische Snapshot-DTOs, registrierte Mod-Type-IDs/Codecs und systembezogene deterministische Commit-Reihenfolge. Arch intern, Domain-API/Read Views/Rules/Save ohne Vendor-Handle. Keine übergenerische ECS-Wrapper-Schicht.

Begründung: alle vier Candidates bestanden konkrete Microbench-/Roundtrip-Prüfung; Arch hat plain struct components, .NET 10, kontrollierbare Query-API, dynamische Komponente aus getrennter DLL vor und nach World-Erzeugung praktisch aufgenommen, reine managed Core-Integration auch in Godot. Friflo vorab geladen ebenfalls möglich, aber spät nicht registriert und Typgrenze dokumentiert. Flecs.NET benötigt native Bibliothek. SimpleColumns wäre viel zusätzliche Enginearbeit, nicht nötig ohne nachgewiesenen Bedarf.

Konsequenz: keine native Query-Reihenfolge als Gameplay-Regel; order-abhängige Writes sortiert committen. Kein Hot-Reload-Versprechen; Mod-Typen vor Matchstart fixieren. Bis 00.4 finalisieren anhand T03/T05, Windows-Praxistest und Nutzerfreigabe. Arch-Upgrade und ggf. Ersatz bei funktionalem Blocker möglich.

Details, gemessene Werte und Grenzen: [T02-Evaluierung](../development/evaluation/T02_ECS.md).
