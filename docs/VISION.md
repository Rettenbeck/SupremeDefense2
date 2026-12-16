# Vision

SD2 ist eine erweiterbare Tower-Defense-Plattform, keine Nachbildung eines existierenden Spiels. Ausgangspunkt ist die eigene frühere C++-Engine Supreme Defense. Wir nutzen RTS-Technik, behalten Tower Defense als Spielkern und entwickeln originale Inhalte. Die bisher genannten Fraktionen und UI-Beispiele sind Illustrationen, keine festgelegten Designs.

## Fünf Säulen

1. **Tower Defense:** PvE-Verteidigung gegen Waves, kooperativ oder individuell, Mazing oder fester Gegnerweg; Tower War sekundär.
2. **Asymmetrische Fraktionen:** Unterschiedliche Ressourcen, HQs, Produktionssysteme, Buffs, Technologien und ggf. Automatisierung. Mechanisch dürfen sie sich fast wie unterschiedliche Spiele anfühlen.
3. **Automatisierung:** Verteidigungsanlagen reagieren selbstständig, perspektivisch vom Spieler programmierbar. Automatisierung soll strategische Entscheidungen verstärken, nicht zum Zwang werden.
4. **Analyse und Optimierung:** Statistiken, nachvollziehbare Werte, detaillierte Tooltips, Sandbox/Versuchsreihen als langfristige Chancen. Nerdige Tiefe ohne Einstiegshürde.
5. **Offene Engine:** Komposition, menschenlesbare Rules, offene Schnittstellen, reproduzierbare Simulation, Modding, kuratierte Szenarien und frei kombinierbare Inhalte.

## Designprinzipien

Mechanismen statt Sonderfälle, Komposition statt Vererbung, transparente Werteherkunft, deklarative Kompatibilität, stabile Bedienbarkeit, deterministische State-Änderungen. Architektur soll Erweiterungen ermöglichen, aber konkrete Features erst bei Bedarf umsetzen. Eine einfache erste Präsentation und spielbarer Vertical Slice haben Vorrang vor ausgefeilter Grafik und generischen Abstraktionen.

## Bewusste Grenzen

- Kein allgemeines RTS-PvP, keine direkte manuelle Auswahl von Schusszielen, kein hektisches Micro, komplexe Gegner-KI oder Formationsbewegung als Pflicht.
- Keine gegenseitige Gegner-Kollisionsauflösung, kein Fog of War. Kein Friendly Fire im Standardspiel (physische Geschossobstruktion ist separat).
- Flache Karte, eine zusammenhängende Welt, keine Krater (auch nicht grafisch), kein Terrainerschaffen. Keine klassischen Baustellen für erste Version.
- Keine garantierte Turing-Vollständigkeit, keine Engine für jedes Genre, keine ewige Replay-Kompatibilität, keine feste Performancegarantie.
- Steam, 3D, GPU-Fluids, visuelle/physische Programmierung, Skripte und Editoren später; keine Voraussetzung für First Playable.
