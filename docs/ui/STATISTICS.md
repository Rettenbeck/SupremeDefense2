# Statistik und Analyse

REQ-STAT-001–003. Der Nutzer möchte Schaden, Last Hits, erwirtschaftete Ressourcen etc. pro Turm sehen. Statistiken gehören zur Identität des Spiels, erleichtern Optimierung und Balancing.

| Scope | Beispiele |
|---|---|
| Waffe | Treffer/Fehlschüsse, abgefeuerte Projektile, effektiver Schaden je Typ, theoretischer/tatsächlicher DPS |
| Turm/Einheit | aufsummierter Schaden, Kills, Ressourceneinnahmen, Kosten, Lebens-/Aktivzeit |
| Aura/Buff | betroffene Gegner, Wirkzeit, Verlangsamungsdauer; nicht automatisch kausaler Zusatzschaden |
| Schild | absorbierter Schaden, Energieverbrauch |
| Generator | Produktion, Fluss/Auslastung |
| Player/Team | Einkommen/Ausgaben, Schaden, Gebäude, Technologien, Verluste |
| Wave | erzeugte/getötete/entkommene Gegner, Dauer, Schäden |

Last Hit ist Statistik auch bei gemeinsamer Belohnung. Overkill/Absorption/HP-Schaden klar unterscheiden, DPS-Fenster und Nenner dokumentieren. Besitzwechsel oder zerstörter Turm: Attribution und Historie explizit festlegen, nicht blind aktuell Owner nachschlagen. Verlangsamung kann große Wirkung haben ohne eigenen Schaden. Exakter zusätzlicher kausaler Schaden erfordert hypothetische Vergleichssimulation; zunächst direkt messbare Kennzahlen. Effizienz (Schaden pro Gold etc.) kontextabhängig, nicht alleinige Qualitätsmetrik.

Technik: Simulationsereignis mit Source, Target, Tick, Damage/Reward/Context; Stat-System aggregiert. Gameplay-relevante Werte (z. B. Upgrade nach 100 Kills) gehören in deterministischen Save/Hash/Replay; reine analytische Zeitreihen separat/optional, budgets und Sampling. Bei späterem Feature, das Analytik fürs Gameplay nutzt, Daten explizit in SimState übernehmen. Performance bei 10k Gegnern und vielen Events messen, keine unbeschränkten Event Logs.

Später Diagramme, Replay Timeline, Vergleich verschiedener Turmkonfigurationen, wiederholbare kontrollierte Wellen, Headless Balance-Versuchsreihen, Profiler/Rules Diff und exportierbare Ergebnisse. Keine erfundenen Testdaten als reale Messergebnisse.
