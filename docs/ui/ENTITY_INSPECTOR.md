# Entity Inspector und Tooltips

REQ-UI-004, REQ-STAT-001–003. Früher Debug Inspector erwünscht: Auswahl einer Entity zeigt ID, Definition, Komponenten, Beziehungen/Owner/Parent, HP, Waffen, Technologien, Buffs und Auren, effektive Werte und Verfügbarkeit. Gameplay-UI lesbar, Entwickleransicht tiefer; kein direktes Mutieren durch Inspector im normalen Match. Spieler soll nachvollziehen können, warum etwas nicht möglich ist.

Beispiel für einen Tooltip (fiktiv):
Basis 100, Munition +20, Team-Forschung ×1,25, Aura ×1,20 → (100+20)×1,25×1,20 = 180. Kennzeichne Herkunft, Scope, Dauer, Stacking/Order, begrenzende Caps und effektiven Wert; tatsächliche Rechnung aus Simulationsregeln, nicht separate UI-Rateformel. Theoretischer DPS vs. tatsächlicher DPS unterscheiden (Trefferchance, Schild, Overkill, Wartezeiten). Bei Waffen separate Stats, Turm aggregiert. Detaillierte Berechnung auf Nachfrage statt alle Erklärungsstrings pro Entity/Tick permanent im Speicher.

Debug Overlays: Navigationspfad/Flow, Footprint, Reichweite, Zielpriorität, aktuelle Buff-/Auraeinflüsse, BuildArea, Desync-Diff, Performance. Analyse-/Test-Sandbox später. Nerdige Tiefe soll optional sein, nicht die Spielbarkeit für gewöhnliche Nutzer verschlechtern.
