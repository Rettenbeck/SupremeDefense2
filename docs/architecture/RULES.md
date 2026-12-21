# Rules, Definitionen und Formate

REQ-RULE-001–005, REQ-SEM-001–002, REQ-SAVE-003. Standard-Rules sollen jederzeit funktionieren/exportierbar sein, ohne externe Datei. Nutzer meinte Absicherung gegen verlorene Datei, nicht zwingend C#-Literalcode. Bevorzugt Standard-JSON in den Quellcode-Ressourcen, beim Build eingebettet; Registry kann aus JSON oder registrierenden Mods befüllt werden. Originalstandard unverändert; alternative Rules bewusst auswählbar. Kein stiller Fallback bei defekten Custom Rules.

Stabile unveränderliche Definitionen pro Match vs. Runtime-Komponenten. Definitionen enthalten Entities/Children/Komponenten, Ressourcen/Schadensarten, Karten, Waves, Fraktionen, Technologien, Abilities, Conditions/Effects, Presentation/Kompatibilität etc. Runtime referenziert Definition-ID und enthält HP, Cooldowns etc. Namespaced IDs als Vorschlag (z. B. core:cannon). Schema-/Engine-Versionen und JSON Schema für VS Code. Parser/Registry validieren Typen, Referenzen, erlaubte Werte, Parent-/Definition-Zyklen, erforderliche Mechanismen/Mods und Karten-/Fraktionsvoraussetzungen.

```json
{
  "schemaVersion": 1,
  "id": "core:standard",
  "entities": {
    "core:tower": {
      "components": {"health": {"maximum": 500}, "footprint": {"width": 2, "height": 2}},
      "children": [{"definition": "core:weapon_cannon"}]
    },
    "core:weapon_cannon": {
      "components": {"weapon": {"range": 12, "cooldownTicks": 30, "projectile": "core:shell"}}
    },
    "core:shell": {"components": {"projectile": {"speed": 20, "damage": 50}}}
  }
}
```
Beispiel illustriert Beziehungen, Werte/Namen keine verbindliche Schnittstelle.

## T05-Probe (v0.0.3)

[ADR 0005](../adr/0005-rules-persistence-mod-registry.md) und [T05](../development/evaluation/T05_RULES_MODDING.md): eingebettete Default-Rules, Objekt-Merge-Patches in expliziter Reihenfolge, arrays replace, null delete, SchemaVersion nicht patchbar, validate/normalize nach Merge; typed Registry, strikte numerische Strings (int64/uint64 und Fixed6), kanonische JSON-Hashprobe. Tags/Capabilities/Requirements separat; Presentation später. Echte Probe-Fixtures, keine endgültige Schnittstelle.

## Patches

Vollständige Basis + geordnete Teilpatches (z. B. nur Reichweite eines Waffentyps) → Merge → Validierung + Normalisierung → Effective Rules. Effektive Rules und Hash werden in Match/Lobby/Snapshot/Replay verwendet, nicht ausschließlich Patchpfade. Reihenfolge explizit (spätere Änderung priorisiert nach definierten Regeln); eindeutige Semantik für Arrays, Add/Replace/Remove, Null, Konflikte und fehlende Referenzen. Naiver rekursiver Merge allein ungeeignet; T05 bevorzugt Merge Patch (Objekt-Root-Variante), vollständige Provenance/gezielte ID-Operationen später prüfen. Fehlermeldungen mit Definition/Patchpfad. Reproduzierbare kanonische Darstellung unabhängig von whitespace und JSON property order.

Export vollständiger Standard-/effective Rules, Import optionaler Teilpatches; aus Save/Replay Rules extrahieren, ohne Runtime zu laden soweit möglich. Runtime darf statische Rules nicht verändern. Hot Reload während laufendem Match nicht beschlossen. Langfristig Rules Editor mit Schema/Validator, Rules-Diff, Szenario/Karteneditor. Kompatibilitäts- und UI-Metadaten siehe Nachbardokumente.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/03_SUBSYSTEM_CONTRACTS.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

## Produktionsstand 02.1

[Rules Foundation](../development/implementation/PHASE_021_RULES.md) ist die maßgebliche konkrete Implementierung: schemaVersion 1, id geschützt, entities mit core:kind/core:position/core:motion und Child-IDs, immutable typed Registry, strict Merge/Normalize/Hash; die obige Gameplay-Skizze ist nicht gültige aktuelle Rules. Schema und Defaults eingebettet; kein Mod-Loader/Editor. StateHash v2 bindet effektive Rules.

**02.2:** Zwei optionale Codecs core:wallet/core:deploy, typed ResourceAmounts, referenzvalidierte Zieldefinition und Permission, Kosten; Standard-Rules bytegleich und kein endgültiges Ability-/Ressourcenschema. [02.2](../development/implementation/PHASE_022_SESSION.md).
