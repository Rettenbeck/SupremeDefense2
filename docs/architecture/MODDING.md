# Modding und Erweiterbarkeit

REQ-MOD-001–004. Maximale Erweiterbarkeit innerhalb RTS/TD; Open Source kann weitergehende Forks erlauben, aber keine offizielle Garantie für beliebige Genres. Drei Ebenen:
1. Data Mods: Definitionen/Rules-/Map-/Balance-Patches, neue Fraktionen durch Kombination bestehender Mechanismen.
2. Code Mods: registrierbare C#-Assemblies über dokumentierte API, neue Komponenten, Systeme, Commands, Abilities, Effects, Conditions, Ressourcen, Schadensarten, Modus-/Siegregeln. Client UI-Erweiterung separat.
3. Harmony-/Engine-Patches: tiefer Zugriff, geringer Stabilitäts-/Determinismusanspruch, keine frühe Pflicht.

T05-Probe: [ADR 0005](../adr/0005-rules-persistence-mod-registry.md), [Ergebnisse](../development/evaluation/T05_RULES_MODDING.md). Separat kompilierte trusted C#-DLL registriert unbekannten Component-Typ samt unabhängiger Tickfunktion, Arch-State/Codec/Roundtrip/Replay demonstriert. Typ-Registry Freeze, Manifest/Hash geprüft, data-only Extract lädt keine DLL. Nicht allgemeine API, kein Harmony/DependencyResolver oder Sandbox.

Manifest: stabile IDs/Version, Engine-/API-Kompatibilität, Abhängigkeiten, Konflikte, Load Order, Prüfsummen relevanter Inhalte; Klassen/Komponententyp-IDs nicht von Assembly-Reflection-Enumeration abhängig machen. Explizite Registrierungsphase vor Rules-Validierung. AssemblyLoadContext/Harmony-Kompatibilität mit ausgewählter .NET/Godot-/Packaging-Strategie prüfen; dynamischer Code kann Trimming/AOT/Hot Reload erschweren. Offizielle API soll Harmony möglichst selten erfordern. Simulationsrelevante Mods in Lobby/Snapshot/Replay exakt identifizieren. Rein visuelle Mods dürfen nicht State mutieren; nicht jedes als visuell deklarierte DLL ist automatisch sicher.

Code Mods sind ausführbarer Code mit u.U. vollen Prozessrechten. Keine automatische Installation/Ausführung nur durch Join/Save/Replay. Vertrauen, explizite Zustimmung zu lokal installierten geprüften Mods, Integritätschecksumme ist keine Sicherheitsgarantie. Untrusted Daten validieren, keine willkürliche Typinstanziierung. Ingame-Automation bleibt eingeschränkte deterministische Gameplay-Logik, nicht CLR-Plugin-Ausführung. Steam Workshop optional später; Rechte/Lizenzen, Abhängigkeiten, Distributions- und Sicherheitsfragen vor öffentlicher Freigabe prüfen.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/03_SUBSYSTEM_CONTRACTS.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.
