# Changelog

## v0.0.1 – 2026-12-18

- T01/T02 technische Recherche mit offiziellen Quellen und ADR-Vorschlägen; Empfehlung .NET 10 LTS, C# 14, Godot 4.8 .NET, Arch 3.2.0.
- Eigenständige net10.0-Probe speist CLI und Godot, eingebettetes JSON, gleiche Fingerprints inklusive Arch; Linux-Headless tatsächlich ausgeführt, Windows CLI Cross-Publish erfolgreich (nicht gestartet).
- Vergleichsprobe mit vier ECS-Backends, 17.509 Entities, drei Messläufen, kanonischen Zustands-/DTO-Roundtrip-Checks, Ownership/Parent-Test; separate DLL-Registrierungsprüfung.
- NuGet-/SDK-Pins, Quellcode, Logs und Reproduktionsanleitung, optionaler Windows-PowerShell-Test.
- Keine Spielengine, Grafik-/Windows-Export-/Gesamtspielprüfung, keine Lizenzentscheidung. Nächster Teil: T03/T04, Nutzerfeedback zu T01/T02.

## v0.0.0 – 2026-12-16

### Hinzugefügt
- Initiales, ausschließlich dokumentarisches Git-Repository.
- Konsolidierte Vision, Anforderungen mit stabilen IDs, Entscheidungen, Begriffe, offene Fragen und Risiken.
- Fachkonzepte für Gameplay, ECS/Rules/Determinismus, Navigation, Netzwerk, Persistenz, Modding, Frontend, Automatisierung und Statistiken.
- Revisions- und Testworkflow, Performanceziele, Roadmap, technische Evaluierungsaufgaben und Protokollvorlage für ADRs.

### Nicht enthalten
- Kein Spielquellcode, keine ausführbare Anwendung, keine installierten .NET-/Godot-Abhängigkeiten.
- Keine entschiedene Lizenz, keine öffentliche Veröffentlichung, keine verifizierten Bibliotheksversionen.
- Keine nachgewiesenen Performancewerte oder Runtime-Tests.

### Nächste Iteration
Phase 00.3: T01 (C#/.NET/Godot) und T02 (ECS) beginnen; Ergebnisse und Prototypnachweise in der Dokumentation festhalten.
