# ADR 0005 – Rules, Persistenz und Mod-Registry

Datum 19.12.2026 · Status: vorgeschlagen; T05-Probe bestanden, API-/Deployment-/Formatgates offen.

Vorschlag: Standard-Rules als eingebettetes JSON, Effective Rules aus vollständiger Basis plus geordnete Objekt-Merge-Patches (Objekte rekursiv, Arrays/Skalare ersetzen, null löschen, schemaVersion nicht patchen). Definitionen namespaced, Runtime getrennt; strikte JSON- und semantische Validierung mit JSON Schema als Editor-Hilfe. System.Text.Json mit explicit codecs/typed DTOs. 64-bit Rohzahlen/IDs/RNG als verlustfreie Dezimalstrings, Fixed6 als normalisierte Dezimalstrings, kleine JSON Integer Tokens im Safe Range, keine impliziten Floats. Kanonischer versionierter Rules-Hash über normalisierte sortierte JSON-Struktur, Arrayreihenfolge relevant. Type-ID-Registry vor Match fixieren, trusted local code only, keine automatischen CLR-Typen, keine spontane Mod-Aktivierung beim Dateiimport. Expliziter Modmanifest/Hash/Loadorder in Saves/Replays, Rules data-only extrahierbar.

Alternativen: RFC 6902 (spätere gezielte Operationen), Newtonsoft.Json, C#-hartcodierte Defaults, Binary Save. Weder generische XML/JSON-Merge noch native ECS-Handles serialisieren. Der Proof mit Default, 2 Patches, dynamischer DLL und Arch-Component-State hat bestanden. T03/Persistenz-Schema/Hash konkret in 00.4 spezifizieren; keine eingefrorene API. Modvertrauen, Dependency Resolver, transitive Hashes, API Evolution und System-/Effect-Registries weiter ausarbeiten.

[T05-Details](../development/evaluation/T05_RULES_MODDING.md).
