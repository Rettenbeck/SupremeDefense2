# Multiplayer und Session

REQ-NET-001–006, REQ-CMD-003–004. LAN und Internet sind Anforderungen. Serverkoordiniertes Lockstep mit Snapshot-Support ist bevorzugter, via T06 konkret getesteter Kandidat; kein produktiver Transport. Singleplayer benutzt gleiche Session- und Command-Schnittstelle lokal. Headless Session-Host optional als Dedicated Server (kein spielender Host nötig, Testbarkeit, entlastet Host-Prozess, kann ohne ursprünglichen Mensch laufen; Deployment/Sicherheit zusätzlicher Aufwand). Keine frühen öffentlichen Serverlisten.

## T06-Evidenz (v0.0.3)

[ADR 0006](../adr/0006-session-lockstep-transport.md), [T06](../development/evaluation/T06_NETWORK.md). Acht separate .NET-Clients und Host über TCP-Loopback; deterministische T03-Ticks, Rechte/Seq/Dedup, Pause/Ping/Resume, Save bei 60 und neue World/Listener/Spielerbelegung bis 120. Gleiche echte Batches trotz künstlicher Delay/Drop-Inputs; virtueller Loss/Reorder/Retry und tatsächlicher Desync-Diff. Per-Tick-Barrier bei 2 × 50ms Delay ca. 108 ms; spätere Input-Delay/Pipeline und Hashchecks ohne per-tick Barrier empfohlen, nicht implementiert. Nur Loopback, keine Internet-/LAN-/Windows-Sicherheits-/Transportgarantie, keine vollständigen Mod-States.

## Vorschlag Protokoll

1. Lobby: Engine-/Protokollversion, effective Rules/Hash, relevante Mods/Hashes/Load Order, Map, Seed, Setup, Player/Team-Zuordnung validieren.
2. Teilnehmer sendet Commands; Host authentifiziert Controller, prüft Zuordnung, ordnet Tick und Sequenz zu und veröffentlicht verbindlichen Batch (auch leer).
3. Alle Clients inklusive Host simulieren gleiche Batches; Game-Conditions validieren zum Ausführungszeitpunkt. Eventuelles Input Delay, Deduplication, Packet Ordering/Reliability, Late Commands und Abbrüche noch zu bestimmen.
4. Regelmäßig kanonischen State Hash für gleichen Tick vergleichen. Desync-Diagnose und Snapshot-basierte Resync als Erweiterung. Replays aus Batches.
5. Save koordinierte Tick-Grenze. Neuer Host kann Save laden und Lobby mit neuen Teilnehmern eröffnen, bestehende Ingame-Spieler umbesetzen/zusätzlich besetzen (nicht notwendigerweise neue Player-Entities erschaffen).

Netzwerk- und Gameplay-Identitäten strikt getrennt, 8 menschliche Teilnehmer ist Ziel, nicht zwangsläufig 8 Ingame-Player. Mehrere Controller gleichberechtigt für denselben Player, konkurrierende Commands geordnet. Kein FoW und kein competitive anti-cheat-Versprechen: Clients kennen vollständigen State. Host validiert Commands und sensible Inputs; Lockstep schützt nicht vor manipulierten Clients. Trust-Modell insbesondere bei Mods.

## Offene Technik

LAN Discovery, direkte Verbindungen/Ports, Internet-Lobby/NAT/Relay, optional Steam Networking/Steam Lobby; konkrete Transportlib und Paketformat prüfen. Globale Pause stoppt Simulation, nicht Session/Netzwerk. Host-Abbruch, Reconnect, Watchdog/timeouts und unbesetzte Spieler offen; Live Join in Progress später. Dedicated Mode leicht aus Headless-Konzept ableitbar, Betrieb/Packaging noch nicht zugesichert. Reliable transport ist nicht gleich Gameplay-Korrektheit. Ein langsamer Client kann Lockstep ausbremsen; Input Buffer/Leistungsanforderungen messen.

**Arbeitsbaseline v0.0.6:** [Technische Spezifikation](../specification/03_SUBSYSTEM_CONTRACTS.md) konkretisiert diese frühen Skizzen. Keine Produktionsimplementierung oder API-Freigabe; offene Fragen bleiben erhalten.

**02.2:** LocalSession single-writer, feste Participant-/Player-Zuordnung, shared Player, seq/next-tick, bounded admission Queue, Pauseautorität und versiegelte immutable Batches. Kein Netzwerk/Auth/Live Join/Save. [02.2](../development/implementation/PHASE_022_SESSION.md).

**02.3:** Resume aus validiertem Checkpoint beginnt neue lokale Teilnehmer-Epoche, Bindings neu aus Live-Playern, unbesetzte Player bleiben erhalten. Unversiegelte Requests, Pause, ClientSeq nicht restauriert; kein Netzwerkprotokoll. [02.3](../development/implementation/PHASE_023_SNAPSHOT.md).

**02.4:** ReplayRecords enthalten exakt den für Session, spätere Netzwerkübertragung und Playback gemeinsamen kanonischen Batch und den resultierenden Hash, ohne Participant-/Pause-/Queue-State. Kein Transport hinzugefügt. [02.4](../development/implementation/PHASE_024_REPLAY.md).
