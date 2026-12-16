# Dynamisches Command Panel

REQ-UI-002–003, REQ-SEM-001–003. Fraktions-/Entity-spezifische Aktionen müssen automatisch angezeigt werden, ohne wechselnde Buttonpositionen bei fehlenden Kosten, Cooldown, temporärem Buff oder Forschung. Semantisches Design: gleiche Gruppen/layout für vergleichbare Funktionen, nicht an konkreter Klasse oder ECS-Enumeration hängen. Gewünscht: verlässliche Hotkeys/Muskelgedächtnis.

Vorschlag für Presentation-Metadaten (kein verbindliches Format):
```json
{"id":"core:overcharge","presentation":{"group":"combat","preferredSlot":2,"sortOrder":30,"semanticAction":"core:overcharge","visibility":"showWhenUnavailable","icon":"core:overcharge"}}
```

| Zustand | Anzeige |
|---|---|
| Vorhanden/ausführbar | aktiver Button |
| Kosten/Voraussetzungen fehlen | deaktiviert mit Grund |
| Cooldown | gleichbleibender Slot mit Restzeit |
| Forschung fehlt | gesperrter/reservierter Slot, sofern definiert |
| Fähigkeit grundsätzlich nicht vorhanden | reservierter/leer gelassener Slot oder Gruppe nicht angezeigt (Layout-Konvention noch definieren) |

Gruppen z. B. Kampf, Produktion, Upgrade, Utility, Transfer. Stabile Slot-Reservierungen und deterministische Konfliktauflösung bei kollidierenden Mod-Präferenzen; für viele Abilities weitere Kategorien/Seiten, keine laufende Neusortierung durch Availability. Präsentation ist kein Recht: tatsächliche Availability wird durch Validator/Read Model ermittelt. Gemeinsame Actions in Multi-Select über semanticAction plus kompatible Parameter (z. B. Schnittmenge der Prioritäten), Typ- und Rechteprüfung. Zeige ggf. teilweise ausführbar statt irreführend gemeinsamer Schaltfläche. Welche Slots für erst später erworbene unbekannte Fähigkeiten reserviert werden können, offen.

Ressourcenleiste und Produktionspanel aus Rules/Runtime; keine fest verdrahteten Gold/Energie-Buttons für jede Fraktion. Betrag/Kapazität/Fluss, Queue, Fortschritt, Lager und Gründe für blockierte Jobs sichtbar machen.
