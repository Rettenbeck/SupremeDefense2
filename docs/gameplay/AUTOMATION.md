# Automatisierung als Gameplay

REQ-AUTO-001–004. Ziel: Strategie ohne hektisches Micro; für Experten potenziell eigenes Genreprofil „Programmable Tower Defense“. Kein Zwang für Einsteiger. Früh konsistente Commands/Conditions/Queries, Ausbaustufen erst anhand echter Spielmechaniken implementieren.

## Ausbaustufen

1. Wiederholbare Produktionsaufträge.
2. Auto-Cast wenn Conditions/Cooldown/Kosten erfüllt.
3. Spielerdefinierte Auslöser, z. B. Feindzahl oder Ressourcenreserve.
4. Verknüpfungen zwischen Sensoren, Produktion, Movement und Placement.
5. Programmierbare Logik: Variablen/Register/Zähler, mathematische/logische Operationen, Timer, Signale, Ereignisse, Filter und Aktionen.
6. Autonome Verteidigungsfabrik, welche auf Bedrohungen reagiert und ihre Anlagen erweitert.

Beispiel (kein festes API): Wenn >5 Gegner in Sektor Nord, weniger als 3 Verteidiger (inklusive Aufträge) und mindestens 200 Gold oberhalb einer Reserve, dann MobileDefender produzieren, auf Fertigstellung warten, Einheit nach Nord schicken. Bei >15 Gegnern einen Turm an einem definierten gültigen Bauplatz vorproduzieren und platzieren. Bei weniger als 200 Energie Generator bauen oder nichtessentielle Verbraucher abschalten. Prioritäten bestimmen die Reihenfolge bei knappen Ressourcen; derselbe Validator wie für menschliche Befehle. Automatisierung braucht geeignete Zielparameter, keine Umgehung durch direkte State-Writes.

## Experimentelle Formen

- Visueller Graph-Editor (Sensoren, Logikgatter, Variablen, Actions); zugänglich ohne Programmierung.
- Physische Signalgebäude mit Sensorreichweite, Kabel/Verbindungen, Speicher und Logik – Minecraft-artige emergente Schaltungen als Inspiration, kein Nachbau. Kann eine Fraktion prägen; einfache Komfort-Auto-Casts sollten allen offen sein.
- Eigene kleine sandboxed DSL; nicht gleichbedeutend mit frei ausführbarem C#-Modding.
- Export/Import von Automatisierungs-Blueprints mit Rules-/Capability-Abhängigkeiten.
- Halbaddierer (XOR-Summe + AND-Übertrag) illustriert elementare Logik. Universelle Berechenbarkeit/Turing-Vollständigkeit keine Anforderung.

## Technische Leitplanken

Ingame-Automation innerhalb des deterministischen Simulationskerns, nicht auf Client/Wandzeit. Nur erlaubte Queries und Commands als jeweiliger Player; keine beliebigen Speicher-, Datei-, Netzwerk- oder Systemzugriffe. Änderungen der Programme/Bedingungen sind aufgezeichnete Commands, automatische Resultate werden deterministisch rekonstruiert. State (Variablen, Timer, ausstehende Aktionen, Signalspeicher) gehört bei Einfluss auf zukünftige Ticks ins Snapshot/Hash. Ereignisbasierte/priorisierte Auswertung und Prüfintervalle; Instruktions-/Query-/Command-Budgets pro Tick und pro Programm/Player, deterministische Fehler-/Yield-Regeln. Zyklen mit definiertem Update-Takt (z. B. vorheriger Tick), kein unbeschränktes rekursives Triggern. Bei mehreren Regelwerken feste Ausführungsreihenfolge und atomare Kosten. Debugger/Signalwerte, Begründung „wartet / fehlgeschlagen / ausgeführt“, Möglichkeit zum Abschalten. Konkrete Sprach-/Graphsemantik und Kostenmodell offen.
