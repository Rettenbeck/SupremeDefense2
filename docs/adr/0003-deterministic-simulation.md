# ADR 0003 – Deterministische Simulation

Datum: 18.12.2026 · Status: vorgeschlagen; T03 Linux-Probe bestanden, Windows-/T05-Gates offen.

Kontext: REQ-SIM-001–006, REQ-CMD-001–004, REQ-SAVE-001/002/004.

Vorschlag: feste Tickdauer (30 TPS Ausgangskandidat), int64 mit Dezimalskala 10⁶ und Int128-Zwischenwerten, geprüfte Wertebereiche und Runden zur Null, Rate/Tick-Rechenrest als Simulationsstate. PCG XSH-RR 64/32 mit explizitem Zustand/Stream-ID. Commands durch autoritative Tick/Sequenz sortieren; ECS-Query nur für unabhängige Writes, sonst stabile Game-ID/semantischer Tie-Break. Systemorder als Bestandteil der Sim-Version. Hash über explizit versionierte, kanonische Felder (SHA-256 Referenzformat, nicht JSON-/Raw-Memory-Hash); Diff auf Statepfad, Replay an jeder Tick-Grenze rekonstruierbar.

Alternativen: Float/Double, decimal, Q-Format, bestehende Fixed-Point-Libraries oder RNG-Algorithmen, JSON-Hash. Nicht als generelle Performance-/Präzisions-Rangliste getestet; Auswahl wegen expliziter, transparenter Semantik und geringer Integrationskosten. Hash-Kosten, Serialisierungsformat, Budget und konkrete Stream-Registry vor Produktion/mit T05/T08 evaluieren.

Nachweis: [T03](../development/evaluation/T03_DETERMINISM.md), 600-Tick-Hashkette, Save/Replay inklusive zweiter Prozess, PCG-Referenz und Rechenrest, gezieltes Desync-Diff. Kein deterministischer Vollspiel-, Mod-, Plattform- oder Threading-Nachweis.
