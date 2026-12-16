# Kampf

REQ-COMBAT-001–006, REQ-BUFF-001–003. Türme, mobile Verteidiger, ggf. andere Entities besitzen Waffen als strukturelle Child-Entities, jede mit eigenen Basis-/effektiven Werten, Zielpriorität, Reichweite, Cooldown, Feuerrate und Angriffseigenschaften. Ein Turm kann mehrere Waffen haben. Bereits abgeschossene Geschosse existieren eigenständig, halten notwendige Ursprungsdaten (Owner/Schadensattribution, Snapshot vs. Live-Modifikatoren noch klären).

## Schaden

Frei definierbare Schadensarten statt festem C#-Enum; ein Angriff kann mehrere Komponenten enthalten. Beispiel 100 kinetisch, 50 thermisch. Resistenzen/Verwundbarkeit, Schilde, Rüstungen, ggf. Crits und Spezialschutz. Vorgeschlagene Pipeline (noch keine festgelegte Reihenfolge):
1. DamageRequest mit Quelle, Ziel, Typen und Werten.
2. Ausgangsmodifikatoren.
3. Verteidigungsmodifikatoren (Resistenz/Rüstung).
4. Absorption, z. B. Schild.
5. Rest auf HP; Tod/Despawn unterscheiden.
6. Events/Statistik und reaktive Effekte.

Beispiel: 100 × 0,60 + 50 × 1,20 = 120; Schild absorbiert 60 → 60 HP-Schaden. Keine Balancing-Vorgabe. Damage clamp, Overkill, Typ-Reihenfolge, Schilde/Armor, Immunität, Crit-RNG und Reaktionsgrenzen mit Implementierung klären.

## Zielwahl und Kollision

Keine eigene/verbündete Entity schädigen im Standardspiel. Ob eine eigene Mauer ein Geschoss physisch blockiert ohne Schaden zu nehmen, separat konfigurierbar; Standard noch offen. Wände können Geschosse blockieren, Terrain-/Bewegungs- und Projektilmasken unabhängig. Später Hitscan, Raketen, Strahlen, AoE, Minen, Drohnen usw. als Mechanismen, nicht Pflicht im ersten Umfang. Kontinuierliche Trefferprüfung gegen Hindernisse/Ziele, Tunneling berücksichtigen, eindeutige Trefferreihenfolge.

Prioritäten freischaltbar per Upgrade/Buff. First/Last (verbleibende Wegdistanz statt Luftlinie), Strong/Weak (HP-Kriterium noch definieren), Close (Distanz), Fast, Special (Rules/Mods), ggf. kombinierte Priorität. Gleichstand deterministisch über stabile ID. Mehrere Waffen können getrennt konfiguriert sein, UI bietet gemeinsame Turmsteuerung. Mobile Verteidiger Move-Ability plus dasselbe Kampfsystem, kein direktes Angriffsziel-Micro. Gegner überlappen; Zielerfassung per Spatial Index, nicht alle Waffen × alle Gegner.
