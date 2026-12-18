# Bekannte Einschränkungen – v0.0.2

- Keine Produktionsengine und kein spielbarer Stand. Ausführbarer technischer CLI-/Godot-/ECS-/Determinismus-/Navigation-Probe-Code und Testskripte vorhanden; alle Gameplay-Feature-Implementierungen offen.
- T01/T02-Basis vom Nutzer akzeptiert; Linux Headless und Windows CLI Cross-Publish bestanden. Windows-Run, Godot-Export, GUI/GPU, PowerShell-Ausführung auf Windows, integrierte reale Spiellast und Gesamt-RAM/Native-Memory noch nicht geprüft. Weitere Bibliotheks-/Lizenz-/Hardwareentscheidungen offen.
- Performancezielgrößen bleiben vorläufig. T02–T04 enthalten isolierte Messwerte. T03 nur Linux/einfache Arch-Agents, vereinfachtes Format, keine Mods/parallel/Netzwerk; T04 globaler Rebuild ca. 230 ms (4096², mehr als Tickbudget), dichte Range-Queries über 30 TPS-Budget. Region nur physisch/regelbedingt getrennt, kein inkrementeller/hierarchischer Pfadfinder/Radius/gewichtete Kosten. Keine integrierte Spiel-/Performancegarantie.
- Konkrete technische Vorschläge, Beispiel-JSONs, Klassennamen, UI-Layouts, Fraktionen, Werte und Roadmap-Prioritäten sind keine eingefrorenen APIs oder endgültiges Balancing.
- Keine finale Projektlizenz oder öffentliche Remote-/Steam-Veröffentlichung.
- Historische C++-Referenz nur anhand der bereits sichtbaren früheren statischen Sichtung dokumentiert; Originalarchiv nicht erneut geprüft oder eingebunden. Keine Aussage über dessen Build/Spielbarkeit.
- Konzeption aus sichtbarem Chatverlauf konsolidiert, kein wortgetreues Protokoll und keine Garantie, jede illustrative Nebenidee vollständig zu bewahren. Anforderungen/Entscheidungsstatus bei Bedarf mit Nutzer klären.
- Technisch offene Gameplay-Details und ungeprüfte Annahmen ausdrücklich in [OPEN_QUESTIONS](OPEN_QUESTIONS.md) geführt.
