# ECS und Beziehungen

REQ-ECS-001–005. Eine Entity ist eine stabile Identität mit Komponenten; kann ohne Position oder Sichtbarkeit sein. Spieler, Teams, Ziele, Gebäude, Waffen, Geschosse, Buffs, Waves und Aufträge sind natürliche Entities; nicht jedes Kartenfeld, Grafikpartikel oder numerischer Einzelmodifier. Komponenten sind Daten, Systeme verarbeiten sie.

## Hierarchie

```text
Player #1        Team #7
  (Player verweist auf Team)
Tower #100 (Ownership: #1)
  ├─ Weapon #101 (Parent: #100; effektiver Besitzer geerbt)
  └─ Buff #102 (Parent: #100; Source: #500)
Projectile #200 (Source: #101; eigenes Leben; Owner-/Attributionsdaten)
```

Parent ist strukturelle Zugehörigkeit, nicht Besitz, Team oder Spawnquelle. Frühe Skizze mit World → Team → Player → Tower als Parent ist überholt. Optionaler Parent; Baum/Wald ohne Zyklen. Positionsbindung ggf. Transform/Attachment separat, kein implizites folgen allein durch Parent. Bei Zerstörung eines Turms strukturell abhängige Waffen entfernen; bereits abgefeuerte Geschosse nicht. Bei Transfer nur Besitz ändern, abgeleitete Ownership von Child-Waffen möglich. Spieler-Niederlage löst Spielmoduseffekt aus, nicht generische Parent-Löschung aller besessenen Entities.

Empfohlene Komponenten: Parent, Ownership, TeamMembership, Source/AppliedBy, Target, Transform, Lifetime. Explizite Regeln für gelöschte Referenz (clear, cascade, erhaltene Snapshot-ID, Fehler) je Bedeutung. Stabile numerische IDs, keine rohen Pointers/Objekthashes; keine Wiederverwendung einer alten Referenz ohne Generation/Version. Serialisierung und dynamisch registrierbare Mod-Typen beachten.

## Bibliothekswahl

Kandidaten Arch, Friflo.Engine.ECS, Flecs C# und schlanke Eigenimplementierung. T02 v0.0.1: [Vergleich](../development/evaluation/T02_ECS.md) mit Arch 3.2.0, Friflo 3.6.0, Flecs.NET 4.0.3 und SimpleColumns durchgeführt; Arch ist seit v0.0.2 (Nutzerfreigabe nach T02) bestätigte technische Basis; Produktionsintegration und T05/Windows-Gates offen. Alle Hash-/Roundtrip-Probes bestanden, aber rohe Query-Order bei unterschiedlicher Einfügereihenfolge variierte. Arch und Flecs.NET nahmen spät geladene Mod-Komponente auf, Friflo nicht; Preloading ging auch dort. Keine native Handle-Persistenz. Modset vor Match fixieren. Evaluieren: stabiler Query-/Mutationsablauf, Lifecycle, IDs, dynamische Typregistrierung, serialisierbare Komponenten, Beziehungen, deterministisch kontrollierbare Enumeration, Speicher/GC/Interop, Lizenz und Godot/.NET-Kompatibilität. Arch nutzt Archetypes; Speicherlayout für eigene Massendaten unabhängig festlegen. Profiliere echte SD2-Last (Waffen, Buffs, Projektile, Range Queries), nicht nur triviale Iterate-Benchmarks. Eigene Implementierung nur wenn Anforderungen/verhältnismäßiger Aufwand es rechtfertigen.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/02_SIMULATION_CONTRACT.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

**v0.1.1:** produktive Implementierung in src/SD2.Simulation, siehe [01.2](../development/implementation/PHASE_012_ECS.md). Arch-Handles intern, immutable EntitySpec/EntityState, typisierte Komponenten des kleinen Fundaments, four derived reverse indices. Allgemeine Component Registry/Mod-Relations und gameplaybezogene Attachment- und Ownership-Regeln erst bei konkretem Bedarf.
