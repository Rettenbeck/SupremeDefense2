# Bauen und Produktion

REQ-BUILD-001–010. Drei unabhängige Konzepte: Placement Grid (erlaubte Ankerposition, individuell z. B. 1/32/64 Welteinheiten), Footprint (belegte physische Fläche), Navigation Grid (Pathing-Diskretisierung). Rasterursprung, Rundung/Rotation, Größen und Weltmaßstab noch nicht endgültig. Placement Grid 1 bedeutet feinste zulässige Position, nicht mathematisch kontinuierlich. Footprint kann mehrere Navigationsfelder belegen.

## Bauflächen

Rules können erlauben: überall auf geeignetem Terrain; nur in zugeordneten Regionen; innerhalb Radius von HQ; innerhalb erweiterbarer Zonen von BuildAreaProvidern. Provider definieren Radius, berechtigte Spieler und ggf. erlaubte Tags/Gebäudetypen. Kombination mit allgemeinen Conditions (Forschung, Wave Phase etc.). Semantische Phase bei überlappenden Waves kontextabhängig. Bauen in Waves Standard-fähig, Fraktionen können nur während oder zwischen Waves bauen.

Vorgeschlagene Validierung: Akteur/Berechtigung, Produkt verfügbar, Raster/Mapgrenzen, Footprint/Terrain/Überlappung, erlaubte Bauzone, Voraussetzungen/Phase, Pfaderreichbarkeit. Die Bauvorschau ruft denselben Validator lesend auf, endgültige Prüfung beim Commit des Commands. Ungültige Platzierung darf weder Ressourcen/Produkt noch State verändern. Mazing: alle erforderlichen Spawns und aktiven Gegner bleiben erreichbar; Fixed Routes nicht blockierbar. Dynamische Hindernisse/Revisionscaches invalidieren. Juggling (abwechselnd Bauen/Verkaufen) zunächst nicht künstlich untersagen; später ggf. Kosten/Zeiten/Nähe-Regeln.

## Produktion

Ein aktiver Job je Anlage; Queue für weitere Jobs. Sofortige Produkte (Dauer 0) oder Vorproduktion mit Zeit, dann fertiges Produkt im Lager und als eigener Placement-Command. Bau auf Karte zunächst nicht unterstützt. Struktur:
Verfügbar → Queue → aktiv (Fortschritt in Ticks) → fertig → lagernd → platziert / bei mobilen Einheiten erzeugt.
Drei getrennte Kapazitäten: parallele Jobs (zunächst 1), maximale Queue-Länge, fertiges Lager. Volles Lager blockiert nach Vorschlag bei fertigem Job weitere Produktion, bis Platz frei. Lagerkapazität pro Anlage konfigurierbar, spätere Upgrades. Produktion ist nicht Cooldown einer Ability. Queue und Lager nach Produktion und Platzierung unabhängig.

Vorschlag: Vollkosten bei Einreihen, bei Ablehnung keine Abbuchung; Abbruch/Rückerstattung, Reihenfolge, Besitzwechsel und Anlagenverlust offen. Verkauf eine Gebäude-Eigenschaft (erlaubt ja/nein + prozentuale Erstattung); Basiswert der Erstattung noch definieren. Verschenken über validierten Ownership Transfer, ggf. Ablehnung bei Verlust des letzten HQ/Regelverstoß oder Niederlage am Tick-Ende; konkretes Verhalten offen.

Automatische Produktion und Placement sollen später exakt dieselben Commands und Validierungen verwenden.
