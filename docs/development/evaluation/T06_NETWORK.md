# T06 – Multiplayer, Lockstep und Transport

**Phase 00.3.3 / v0.0.3 · 19.12.2026 · technischer Spike, keine produktive Multiplayer-Engine.** REQ-SIM-001–006, REQ-NET-001–006, REQ-CMD-001–004, REQ-SAVE-001/002/004.

## Architekturvarianten

- Server-authoritative State Sync (Server rechnet, Clients empfangen State/Deltas): robuste autoritative Reparatur und weniger clientseitiger Det-Zwang, aber Netzwerk-/Interpolation-/State-Replication-Aufwand für viele Entities. Nicht gemessen.
- Serverkoordinierter **Lockstep**: Host ordnet verbindliche Commands und simuliert denselben deterministischen Core wie Clients. Kleine Eingaben statt massenweiser Positionen, Replay natürlicher Bestandteil. Requires identische Version/Rules/Modset, Unterschiede/Slow Client und Input Delay problematisch, kein Anti-Cheat. Hybrid mit Snapshots und Hash/Resync als langfristige Ergänzung.
- Transport unabhängig: .NET TCP ist reliable/in-order Stream, framing und Liveness selbst; HOL bei Paketverlust. Referenz für Headless/LAN/Direct-IP, TLS/Auth/Firewall/NAT/Discovery offen. UDP plus reliable channels (z.B. ENet oder GameNetworkingSockets) kann unabhängige Streams und geeignete Retry-Semantik bieten; nicht evaluiert als konkrete Bibliothek. Godot MultiplayerAPI arbeitet mit SceneTree, wir wollen den Headless-Core unabhängig halten. Steam Networking/Relay optional später, kein Steam-Zwang oder heutiges Internetversprechen.

## Aufbau des ausführbaren Experiments

[T06.Network](../../../experiments/T06.Network/) referenziert T03.Simulation tatsächlich; nutzt T05.Contracts DataJson für Wire/64-bit lossless; nicht die dynamische T05-Mod-Welt. 128 Start-Agenten und acht Ingame-Konten, keine TD-Kämpfe/Map, CPU/GPU-Last sehr gering. Listener **auf 127.0.0.1**, dynamischer Port, Hostprozess startet acht echte .NET-Kindprozesse (eigene Arch-Welten), jeweils neue TCP-Sockets mit NO_DELAY, 4-Byte-Big-Endian-Length, max 2 MiB pro Message, strict JSON, keine untrusted öffentlichen Verbindungen. Ausgänge/Fehler gesammelt, Prozesscleanup und Testtimeout 120s; kein Produktionswatchdog. Alle Inputs/Statuses werden pro Runde parallel empfangen. Host sendet Collect, Clients liefern Requests, Host sortiert nach Slot/LocalSeq und weist Tick/Sequence zu, broadcast identischen Batch (auch leer), Host und Clients Step; wartet auf alle Status-Tickhashes. Clients verarbeiten Batch rückwärts (T03 sortiert selbst). Hashvergleich **jedes** Tick als Test, nicht Produktionsprotokoll. Kein Echtzeit-Pacing.

Ablauf:
1. Hello/Welcome mit Generation/Slot, Protocol/Engine/Rules-/Modhash und initialem Snapshot + Statehash. Prüft gemeinsames Compatibility-Objekt, negative Varianten per identischer AdmissionError-Logik. Slots nur feste Testzuordnungen, nicht vertrauenswürdige User-Auth. Keine Mod-DLL; Modhash leerer T03-Modsatz.
2. Slot → Ingame-Player hostseitig; Request mit falschem Player abgelehnt. Duplicate seq identischer Request einmal, konfliktäre seq-Gruppe verworfen; gute Requests sortiert und als T03.Command an Core. Gameplay-Rechte/Kosten weiterhin T03, nicht Host-Transport. In Tick 0 konkurrieren Slot 0 und 1 um 8 Gold, nur eine Spawn-Aktion möglich.
3. Global Pause (Host control) nach 10 Ticks: pause/ping/resume, jeder Client Tick+Hash gleich, keine Batches währenddessen. Kein Policy für menschliche Pause oder queued Commands.
4. Save bei Tick 60 als JSON, Elternprozess verwirft Sim/Listener, lädt Snapshot in neue Host-Session (gleicher OS-Elternprozess, neue World + Listener) und startet komplett neue OS-Clientprozesse. Mapping vorher [0,0,1,1,2,2,3,3], nachher [3,1,0,0,2,3,6,6]. Nicht besetzte Ingame-Player bleiben in State; keine neue Player-ID durch Controllerwechsel. Failover/Live Rejoin nicht implementiert.
5. Replay aus tatsächlichen autoritativen Batches mit neuem T06-Envelope/64-bit-Strings (nicht T03-CLI-Format). Ununterbrochener Replay-/virtueller Fault-Prozess berechnet jeden Tick-Hash, separater neuer Prozess prüft die gespeicherte Hashkette erneut.

## Korrektheit: gemessene Experimente

- Rules-, Mod-, Protocol-, Engine-Mismatch abgelehnt bevor Snapshot, oversized Frame abgelehnt vor Body-Allokation.
- 8 Clients und Host, 60 Ticks, 168 transportseitig weitergeleitete Requests, 77 Gameplay-Rejections, 1 fremder Spieler abgelehnt, 1 Duplicate entfernt, 1 Sequenzkonflikt verworfen. Genaue Hashgleichheit jedes Ticks und bei Pause (24 Bestätigungen).
- Gleicher Start/gleiche Requests erneut mit jeweils künstlichen 8ms Verzögerungen für Slot 7 vor Input und Status, künstlich 6 komplette logische Inputs nach TCP-Empfang verworfen, Retry nach 12ms mit identischem Inhalt. Identische 168 autoritative Commands, gleicher Endhash 51103EAB1364EE68156EE902259CEE7E1512FE8EAD8BADB68CDA635A6A09B408. **Kein tatsächlicher IP/TCP Paketverlust**, es ist absichtliches logisches Drop/Retry auf App-Ebene.
- Gleiches Prefix (12 Ticks) mit 50ms Verzögerung vor Input und Status eines Clients. Gleiches Prefix und Statehash wie Basis, aber teurer Barrier.
- Neue Session vom Save 60, 8 neue Clients, neue Zuordnung, 60 weitere Ticks mit 5 künstlichen Drops/Retry, wieder 24 Pause-Checks. 336 Commands über beide Sessions, ununterbrochener Replay und neuer Prozess gleiches Endresultat DB0DA153394F61899AF6E5677C68584293D458815E4ACD197BD3295687BEFE46.
- Separates deterministisches **virtuelles** Verlust-/Reorder-/Duplicate-Modell: 120 Batches, 18 ausgelassene Erstsends später erneut zugestellt, 24 Duplikate, 96 vorzeitig gepufferte Batch-Ankünfte. Receiver simuliert nur lückenlos autoritative Ticks; jeder Hash gleich, Endhash gleich. Kein UDP-Socket, kein getestetes reales Retransmission-Protokoll; Zustellereignisse vorgegeben, keine wissenschaftliche RTT-/Loss-Verteilung.
- Absichtlich bei Client 1 der 2-Client-Diagnosesession im Tick 6 einen HP-Wert verändert, Hash-Mismatch erkennt und Snapshot-Diff liefert Entity[1].Vital.Hp, Stop danach. Kein Auto-Repair. Host darf fremden Diagnosedaten nicht blind vertrauen; Probe nutzt eigenen trusted Testclient.

## Messdaten

[Raw run](../../../experiments/results/T06-run.txt), [separater Replay-Prozess](../../../experiments/results/T06-replay-process.txt), [Fixtures / Report](../../../experiments/fixtures/T06/). Linux x64, SDK 10.0.405, Runtime 10.0.16, Release. Ein finaler Lauf mit 8+8+8+8+2 Kindprozessen über separate Tests, je Session Ende & Cleanup. Zeit von Collect bis letzter Status einschließlich JSON/Hash/Sim; Pause/Hello/Stop ausgeschlossen, kein Warmup, Median/P95, 12-Tick Fall geringes Sample. Bytes enthalten 4-Byte-Framing und JSON, **keine TCP/IP-Header**, Teilverkehr nur Collect/Inputs/Batch/Status/Retry, nicht Snapshot/Hello/Pause/Stop. Socket loopback, künstliche Delay weder gemessene WAN-RTT noch echter Paketverlust.

| Fall | Ticks | Host median ms | p95 ms | Tick outbound gesamt B | Tick inbound gesamt B |
|---|---:|---:|---:|---:|---:|
| Baseline 8 | 60 | 3,00 | 6,47 | 144392 | 90901 |
| Gleiches Szenario 8, Delay/6 Drop | 60 | 20,53 | 28,87 | 144625 | 91409 |
| Prefix 8, 2 × 50ms Delay | 12 | 108,33 | 174,68 | 32376 | 18674 |
| Restore 8, Delay/5 Drop | 60 | 20,01 | 31,21 | 145772 | 91516 |

Baseline: im Mittel ~301 B outbound und ~189 B inbound pro Client/Tick in diesem JSON-Test (nicht Bandbreitenversprechen). Wenig Verkehr für Befehle, Hash, Kontrollfragen, trotz Zustand auf jeder Instanz; einmaliger Snapshot/Welcome separat. Bei 30 TPS ca. 33,33ms/Tick: hoher Delay trotz gleicher deterministischer State deutlich darüber. Das simple Barrier-Verfahren wäre als Produkt für Internet-Verbindungen nicht ausreichend.

## Empfehlung und Produktionslücken

Protokoll von Transport abstrahieren (nicht universell überdesignen), deterministischen autoritativen Batches/State und Snapshot-Replay behalten. **Input Delay und Pipelining**: Host nimmt Requests für zukünftige Ticks, validiert und publiziert geordnete Batches rechtzeitig, Clients puffern vollständige nächste Batches, Hashchecks periodisch an Tick-IDs, nicht jede Status-Ack als globale Barriere. Puffergröße/Late-Command-Policy/Horizon/Stall/Timeout und adaptive Verzögerung (Host entscheidet, nicht lokaler State), Pause/Save an bestätigten Grenzen festlegen. Kein Client überspringt unerlaubt Ticks oder simuliert aus Wandzeit. Ein zu langsamer Client benötigt klare Rejoin/Disconnect-Policy statt unendlich blockieren. Lockstep weiterhin deterministische Spielzeit, Latenz beeinflusst den Zeitpunkt der autoritativ zugeordneten Inputs, nicht deren Replay. Kein Produktivprotokoll für NAT/Internet, Auth, TLS, Lobby Discovery, Host-Migration, Live-Reconnect, Chat/Assets-Transfer, DoS, Transport-Encryption, persistente Sequenzen, Remote Security, Steam. Windows und reale LAN/WAN-Hardware, T05-Mod-Handshake/Komponentenzustand im Netz, Compression/Bench mit realistischer Maps/Combat-Last offen. T06 zeigt TCP als gut testbare Referenz, nicht endgültige Wahl zwischen Netzwerkbibliotheken.

## Quellen

- TCP RFC 9293 https://www.rfc-editor.org/rfc/rfc9293 (19.12.2026).
- Godot high-level networking https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html .
- Steam Networking https://partner.steamgames.com/doc/features/multiplayer/networking (optionale Relay/UDP-Transport-Alternative, nicht SDK getestet).

## Nachprüfung aus frischem ZIP-Checkout

Locked Restore und Release-Build ohne Warnungen/Fehler; alle T06-Szenarien erneut bestanden. Das erzeugte Netzwerk-Replay war byteidentisch zum mitgelieferten Fixture und dessen separater Replay-Lauf erreichte denselben Statehash. Die Laufzeitmessungen sind nicht als byteidentische Benchmarks zu verstehen. Siehe [Nachprüflog](../../../experiments/results/PHASE-0033-clean-checkout.txt).
