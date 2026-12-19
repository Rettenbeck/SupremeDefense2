# ADR 0006 – Session-Lockstep und Transport

Datum 19.12.2026 · Status: vorgeschlagen; separate TCP-Loopback-Prozesse und virtueller Fault-Test bestanden, Internet/Windows/LAN Discovery offen.

Vorschlag: serverkoordinierter deterministischer Lockstep, gemeinsamer offline/headless/Replay-Core. Host validiert Sessionzuordnung, akzeptiert Requests mit stabilen lokalen Sequenzen, verbindliche tickgebundene sortierte Command Batches (auch leer), alle simulieren, gleiche Tickhashes/periodische Probes. Gesicherter Save an Tick-Grenze, neue Lobby kann bestehende Ingame-Spieler anderen Teilnehmern zuordnen. Kein State-Streaming pro Entity als Standard, kein Anti-Cheat-Versprechen.

Erster Transport: .NET TCP + begrenzte length-prefixed Frames als unabhängige Referenz und LAN/direct-IP Kandidat, **keine endgültige Internet-Transportwahl**. In der Probe nur loopback und keine Auth/TLS; Slots Testidentitäten. TCP reliable ordered, HOL-Latenz; GameNetworkingSockets/Steam relay, ENet oder andere zuverlässige Transportlayer separat vergleichen. Godot Multiplayer-RPC an SceneTree ungeeignet als Core-Pflicht, Godot kann Client sein.

Nicht jede Tick-Ack-Runde blockierend in Produktion: gemessene 50ms Verzögerungen übersteigen 30-TPS-Budget. Host ordnet Commands einem zukünftigen Tick per konfigurierbarem Input-Delay zu; Clients puffern vollständige Batches, simulieren kontrolliert bis Frontier; Hash-Checks periodisch/asynchron mit eindeutigen Tick-IDs. Keine lokale autonome leere Batch/Timeout als State-Regel. Late Commands/Reconnect/Host-Abbruch/Pause/Timeout/Stall, feste Sitzungszuordnung/Authentifizierung/verschlüsselte Verbindungen und NAT/Relay, Liveness, Rate-/Payload-Limits vor Internetbetrieb definieren. Feste Sim-Stufen, nicht unterschiedliche Wall-Clock-Mod-States. Kein automatischer Moddownload. T06 verwendet T03 und T05-Zahlen-Codec, aber kein integriertes T05-Mod-Netzspiel.

[T06-Details](../development/evaluation/T06_NETWORK.md).
