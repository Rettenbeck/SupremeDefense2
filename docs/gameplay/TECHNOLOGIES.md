# Technologien, Buffs und Auren

REQ-BUFF-001–003, REQ-TECH-001, REQ-FACTION-002.

Forschung/Upgrades und Buffs dürfen auf Welt, Team, Spieler, Gebäude, Waffe und weiteren Entities wirken. Gültigkeitsbereich und Filter (Tags, Besitzer, Beziehung, Capability, Radius) explizit definieren. Permanent, temporär, lokal oder besitzabhängig; eine erlernte Technologie kann nach Verlust der Quelle erhalten bleiben, während eine vom HQ gewährte Fähigkeit verloren gehen kann. Globales Upgrade muss nicht tausende Einzel-Entities erzeugen: zentrale Scope-Modifier und bedarfsgerechte Auswertung.

Buff-Entity kann strukturell an Träger hängen, Quelle separat referenzieren. Auren: Radius und Zielbedingung, Effekt auf Gegner/Verbündete; z. B. Slowing, Schadensbonus, neue Fähigkeit oder neue Zielpriorität. Laufzeitstatus (Dauer, Quelle, Stack etc.) und Definition getrennt. Beenden, wenn Dauer abläuft oder gewählte Quelle/Träger-Regel greift.

Vorgeschlagene Modifier-Konzepte: additive/multiplikative Werte, Prioritäten, Clamp/Override; z. B. (Basis + Summe additiver Beiträge) × Produkt multiplikativer Beiträge. Exakte Gruppierung, Rundung, Reihenfolge, Stack-Identität, Refresh vs. Stapeln, Caps, Negation, Source-Lifetime, Cache-Invalidierung offen. Keine direkte dauerhafte Basiswertmutation bei zeitweiligen Buffs. Durch Tooltips Herkunft sichtbar; bei Ablauf darf keine kumulative Rundungsdrift entstehen.

Effekte, die neue Effekte auslösen, müssen deterministisch begrenzt werden (z. B. Ereignisbudget/Tick). Fähigkeiten können durch Buffs gewährt oder entzogen werden. UI soll nicht alle Buttons verschieben, wenn eine Fähigkeit temporär fehlt oder nicht ausführbar ist.
