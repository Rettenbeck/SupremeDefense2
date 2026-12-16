# Wirtschaft

REQ-ECO-001–006. Gold universell im Standardspiel, aber technisch eine normale Ressource mit stabiler Rules-ID. Jeder getötete Gegner kann definierte Goldbelohnung auslösen; am Goal despawnte Gegner nicht. Andere Ressourcen fraktionsabhängig (z. B. Energie aus Generatoren, gebaut ggf. gegen Gold). Datengetrieben, UI dynamisch.

## Mengen und Flüsse

- Amount: aktueller Betrag; Capacity optional/begrenzt (z. B. Gold unbegrenzt, Energie aus Lagergebäuden mit Kapazität).
- Produktion, Verbrauch und Nettofluss in Ressourcen pro Spielsekunde; tatsächliche Flüsse tickgenau. Keine verlustbehaftete Float-Integration. Umgang mit Rundungsresten, Überkapazität/Reduktion eines Speichers, null/negativem Bestand explizit festlegen.
- Diskrete Vollkosten: 100 Gold müssen vor Annahme vorhanden sein; mehrere Kostenarten gemeinsam prüfen und atomar abbuchen.
- Kontinuierliche Kosten: Schild verbraucht z. B. 100 Energie/s; per-Schuss-Kosten ebenfalls möglich. Kein komplexes progressives SupCom-Bausystem als Voraussetzung.

Unterversorgung bewusst offen bis Implementierung: Vollabschaltung, proportionaler Durchsatz, priorisierte Versorgung, individuelle Verbraucherreaktion. Vorschlag: zuerst einfache deterministische Versorgung in eindeutiger Reihenfolge, no partial effect, spätere differenzierte Verhalten. Beispiel: 150 Produktion/s, zwei Verbraucher zu 100/s, 1000 Speicher → 50/s Defizit und 20 s bis leer (vereinfachtes Modell). Verteilung bei leerem Speicher ist nicht entschieden.

## Gegnerbelohnungen

Last Hit und gleichmäßiger Team Split ausdrücklich als Einstellung gewünscht. Last Hit kann zu unerwünschtem Snowballing führen (Nutzerbeispiel Warcraft-3-TD-Erfahrung); Support mit Verlangsamung benötigt ebenfalls faire Anreize. First Playable kann Last Hit als einfachste Variante implementieren; Default für Koop noch offen. Weitere Vorschläge: Schadensanteil, gemeinsamer Pool, Bereichsbesitzer. Definiere berechtigte Spieler, Rundung/Rest, Herkunft bei Besitzerwechsel / neutralem Projektil, getötet vs. despawned, Support und ggf. Abschlussprämien. Statistik von tatsächlicher Belohnungsverteilung getrennt halten: Last Hit kann erfasst werden, selbst wenn Gold ans Team geht.
