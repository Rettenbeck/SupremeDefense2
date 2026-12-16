# Multiplayer und Session

REQ-NET-001–006, REQ-CMD-003–004. LAN und Internet sind Anforderungen. Serverkoordiniertes Lockstep mit Snapshot-Support ist bevorzugter Kandidat, nicht schon evaluiert. Singleplayer benutzt gleiche Session- und Command-Schnittstelle lokal. Headless Session-Host optional als Dedicated Server (kein spielender Host nötig, Testbarkeit, entlastet Host-Prozess, kann ohne ursprünglichen Mensch laufen; Deployment/Sicherheit zusätzlicher Aufwand). Keine frühen öffentlichen Serverlisten.

## Vorschlag Protokoll

1. Lobby: Engine-/Protokollversion, effective Rules/Hash, relevante Mods/Hashes/Load Order, Map, Seed, Setup, Player/Team-Zuordnung validieren.
2. Teilnehmer sendet Commands; Host authentifiziert Controller, prüft Zuordnung, ordnet Tick und Sequenz zu und veröffentlicht verbindlichen Batch (auch leer).
3. Alle Clients inklusive Host simulieren gleiche Batches; Game-Conditions validieren zum Ausführungszeitpunkt. Eventuelles Input Delay, Deduplication, Packet Ordering/Reliability, Late Commands und Abbrüche noch zu bestimmen.
4. Regelmäßig kanonischen State Hash für gleichen Tick vergleichen. Desync-Diagnose und Snapshot-basierte Resync als Erweiterung. Replays aus Batches.
5. Save koordinierte Tick-Grenze. Neuer Host kann Save laden und Lobby mit neuen Teilnehmern eröffnen, bestehende Ingame-Spieler umbesetzen/zusätzlich besetzen (nicht notwendigerweise neue Player-Entities erschaffen).

Netzwerk- und Gameplay-Identitäten strikt getrennt, 8 menschliche Teilnehmer ist Ziel, nicht zwangsläufig 8 Ingame-Player. Mehrere Controller gleichberechtigt für denselben Player, konkurrierende Commands geordnet. Kein FoW und kein competitive anti-cheat-Versprechen: Clients kennen vollständigen State. Host validiert Commands und sensible Inputs; Lockstep schützt nicht vor manipulierten Clients. Trust-Modell insbesondere bei Mods.

## Offene Technik

LAN Discovery, direkte Verbindungen/Ports, Internet-Lobby/NAT/Relay, optional Steam Networking/Steam Lobby; konkrete Transportlib und Paketformat prüfen. Globale Pause stoppt Simulation, nicht Session/Netzwerk. Host-Abbruch, Reconnect, Watchdog/timeouts und unbesetzte Spieler offen; Live Join in Progress später. Dedicated Mode leicht aus Headless-Konzept ableitbar, Betrieb/Packaging noch nicht zugesichert. Reliable transport ist nicht gleich Gameplay-Korrektheit. Ein langsamer Client kann Lockstep ausbremsen; Input Buffer/Leistungsanforderungen messen.
