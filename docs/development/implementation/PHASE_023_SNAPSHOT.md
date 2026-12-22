# Phase 02.3 – Snapshot & Restore (v0.2.2)

Stand 22.12.2026. Nutzer hat 02.2 unter Windows inklusive Hashes vollständig bestätigt ([Rückmeldung](../../../experiments/results/PHASE-023/windows-user-acceptance-022.txt)) und 02.3 freigegeben.

## Umfang und Akzeptanz

| ID | Akzeptanzziel | Nachweis |
|---|---|---|
| S01 | vollständiger immutable Checkpoint an gesunder Tickgrenze; ECS, Wallets, RNG, Pending, Allocator, Seed, Rules, Hash | v1/v2/v3 Roundtrip, 10.000 bewegte Fixture-Entities |
| S02 | lesbarer versionierter JSON-Container und explizite stabile Component-Codecs | 10 Component-IDs, strikte Typ-/Shape-/Versionsprüfung, kanonischer Export |
| S03 | Restore bei Tick 217, Vergleich bis Tick 600 | 601/601 v3-Grenzen, davon 384 ab Save; 384/384 legacy-Grenzen; laufende Bewegung, Kosten, weitere Commands, interne Echo-Intents |
| S04 | gleiche Effective Rules aus Container extrahieren, ohne World/Mod-Ausführung | RulesHash-Neuvalidierung; auch bei unbekannter SimCompatibility oder Modmanifest möglich |
| S05 | neue Teilnehmerzuordnung, unveränderte Player und Wallets | gemeinsame Playersteuerung, neu zugewiesene/ausgelassene Player; neue Sequence-Epoche, Pause/Queue verworfen |
| S06 | ablehnen statt Daten verlieren, vorhandene World unverändert | Tests für fehlerhafte Komponenten, Graph, UTF8/JSON, Hashes/Rules, Modmanifest, Pending, RNG, Wallets |
| S07 | sichere lokale Dateischreibung, CLI, Paket, Regression | temp file in Zieldirectory, Flush/Move, standardmäßig kein Overwrite, separater Check/Rules-Export/Empty-Tick-Resume |

Nichtziele: Replay-Dateiformat/Command-Journal (02.4), LAN/Internet, Mod-Ausführung, Save-Migrationen, Kompression, Autosaves, UI, vollständige Karten/Wellen/Combat. Kein Performanceversprechen für zukünftigen Gameplay-State.

## Architektur

- SimulationMatch.CaptureCheckpoint kopiert die autoritative Frame-Grenze in MatchCheckpoint. Kein live Arch-Handle, kein Session-/Frontend-State. Faulted/disposed/in-step kann nicht gespeichert werden. RestoreCheckpoint baut eine neue World über explicit IDs, validiert Graph/Allocator, Definitionen und Rollen, Motion-Rechenreste, Wallet-Besitzer/Konten, RNG-Identität und offene Intents. Walletbeträge werden nicht aus Start-Rules neu initialisiert. Candidate wird erst bei Hash-Gleichheit zurückgegeben, andernfalls disposed. Alte World bleibt unberührt.
- Neues Projekt SD2.Persistence (Core, Rules, Simulation; keine eigene NuGet-Abhängigkeit, kein Arch/Godot/Session-Zugriff). SnapshotCodec.Encode/Decode prüft Checkpoints durch Candidate-Restore; ein anschließender Match-Restore prüft erneut. Bewusst einfache DOM-Implementierung, kein Streaming. Keine neue Hashversion, v1/v2/v3 kanonischer Hash unverändert.
- LocalSession.Resume(checkpoint, fresh bindings, pause authority) nur für v3; Teilnehmer-IDs und High-Watermarks sind keine Entity-IDs. Ein neuer Teilnehmer darf dieselbe Player-Entity steuern. Unbesetzte Player bleiben erhalten. Unversiegelte Requests, Pause, ClientSeq und bisherige Teilnehmerzuordnung bleiben ausschließlich im alten Session-Objekt. Keine automatische Umleitung oder Vernichtung eines laufenden Matches; der Aufrufer entscheidet erst nach erfolgreichem Restore.
- SnapshotFiles.Save erstellt zuerst vollständige validierte Bytes, schreibt eine eigene temporäre Datei im gleichen Verzeichnis, Flush(true), Close, File.Move, standardmäßig ohne Overwrite. Optionales explizites overwrite im API; CLI verweigert vorhandenes Ziel. Kein universelles Crash-/Stromausfall-/Netzlaufwerk-Durability-Versprechen. Fehler beseitigen eigene temporäre Datei, soweit OS zulässt.

## Wire-Format (Snapshot v1)

Vollständiges tatsächlich erzeugtes Beispiel: [snapshot.json](../../../experiments/results/PHASE-023/snapshot.json). Trennung von formatVersion (Container), simulationCompatibilityId (kanonische Logik), Rules schemaVersion (Definitionsdaten) und Component version. Top-level ausschließlich:

| Feld | Inhalt |
|---|---|
| kind | sd2.snapshot |
| formatVersion | 1 |
| simulationCompatibilityId | sd2.commands.tick.v3 / sd2.rules.tick.v2 / sd2.foundation.tick.v1 |
| simulationMods | leeres Array (keine ausführbaren Mods unterstützt) |
| rulesHash, effectiveRules | normalisierter SHA-256 + eingebettetes vollständiges Rules-Objekt; nur legacy v1 beide null |
| stateHash | kanonischer State SHA-256 (kleine Hexzeichen), nicht Datei-Hash |
| state | completedTick, ticksPerSecond, seed, nextEntityId, rng, pending, entities |

U64 immer kanonischer Dezimalstring (einschließlich IDs, Seed, Tick und PCG-Zustand); Fixed6 als invariant lesbarer Dezimalstring ohne Float. Int32/Versionsfelder JSON-Integer, bool JSON-Boolean. Keine CLR-Typnamen. JSON UTF-8, BOM akzeptiert, keine Kommentare, Duplicate Keys (auch escaped), unbekannte Felder und unsichere numerische Tokens werden abgelehnt. Reihenfolge von Objekten und Entities ist beim Lesen semantisch egal; beim Export ordinal/stabile IDs. pending ist nach Source geordnet, nur Typ sd2.echo/v1 im Legacy-Diagnosemodus; dueTick ist genau nächster Tick. rng: algorithm pcg-xsh-rr-64-32-v1, streamId, state, increment. Komponenten mit version:1 und folgenden Feldern:

| ID | Felder |
|---|---|
| sd2.kind (Pflicht) | value: generic/player/team/tower/weapon/projectile/marker |
| sd2.definition | id: namespaced DefinitionId |
| sd2.attribution | source, owner, team (historische IDs) |
| sd2.motion | velocityX/Y, remainderX/Y, emitEcho |
| sd2.ownership | owner, inheritsParent |
| sd2.parent | parent |
| sd2.position | x, y |
| sd2.target | target |
| sd2.team | team |
| sd2.wallet | balances: Objekt ResourceId -> Fixed6 |

Optionale Komponenten fehlen statt implizitem Default; neutral ownership/None-Relations werden nicht serialisiert. Wallet Null/fehlend unterscheidet sich von leerem Kontoobjekt; Null ist nicht gültiger Wert einer vorhandenen Komponente. ECS-Relationen sind live, Attribution historisch. Limits: 64 MiB Container, JSON-Tiefe 64, 100.000 Entities und Pending-Intents, 256 Modmanifest-Einträge (Extraktion), 64 Konten/Wallet, Rules-Limits wie zuvor. Schutzlimits, nicht finale Gameplay-Grenzen. Kein externes Laden von DLLs, Pfaden oder Netzwerk. Nichtleeres Modmanifest oder unbekannte authoritative Komponenten blockieren Restore. Rules-Extraktion validiert bekannten Envelope/JSON und RulesHash, ignoriert den Simulationszustand bewusst; kein behaupteter StateHash-Nachweis dabei. SHA-256 prüft Übereinstimmung, keine Signatur/Authentizität gegen absichtliche Manipulation. Legacy v1 nur Diagnose, keine Rules extrahierbar. Keine allgemeine Garantie für neue Dateiversionen oder zukünftige Semantik.

## Eigener Test

Im entpackten Win-x64-Programmverzeichnis:

```powershell
.\SD2.Headless.exe --snapshot-demo
.\SD2.Headless.exe --snapshot-demo save.json
.\SD2.Headless.exe --snapshot-check save.json
.\SD2.Headless.exe --snapshot-extract-rules save.json extracted.json
.\SD2.Headless.exe --rules-check --base extracted.json
.\SD2.Headless.exe --snapshot-resume save.json 383
```

Der zweite Befehl erzeugt eine Datei (neuer Name erforderlich), der erste nicht. --snapshot-check prüft auch Restore-Hash. --snapshot-resume führt ausschließlich leere Batches aus (0..10000 Ticks); sein Tick-600-Hash ist absichtlich nicht der Demo-Hash, da die Demo nach Save weitere Spielercommands ausführt. Keine interaktive Spielsteuerung. Erwartete Ausgabe in [demo-Release.txt](../../../experiments/results/PHASE-023/demo-Release.txt); Schluss SD2_SNAPSHOT_PASS, Exit 0.

## Evidenz

257 Tests je Release/Debug fehlerfrei (49 hinzugekommen), unabhängiger Python-Oracle für tatsächlichen JSON-Container, RulesHash und 601 v3-Grenzen. Testfixture ist kein Gameplay; Legacy-Probe hat RNG-basierten Deploy bei Tick 217, PendingEcho bei 218 und weitere RNG-Nutzung nach Laden. Performance-Schutztest 10.000 bewegte Entities prüft Korrektheit, keine Zeit-/Speicherzusage. Ältere CLI-Ausgaben --session-demo, --rules-demo und --verify bytegleich. Ergebnisse unter [PHASE-023](../../../experiments/results/PHASE-023/).

Nächster Schritt 02.4 / v0.2.3 – Replay-Log mit initialem vollständigem Checkpoint, kanonischen Batches (auch leere und gameplay-rejected), frischem Prozess, Rules-Extraktion und Vergleich aller Tickhashes. Windows-Praxistest für v0.2.2 bleibt Nutzer vorbehalten.

Historische T08-Regressionssuite: 42 bestanden, 0 Fehler/Skip. T09-Archiv-Selbsttest inkl. Negativfälle und Notice-Prüfung bestanden; Abhängigkeits-Audit 33 Pakete (Cache-Integrität, kein Sicherheits- oder Signatur-Audit). 119 Anforderungs-IDs und Status/Prioritäten unverändert, keine neuen externen Paketversionen, relative Markdown-Links geprüft.

Zusätzlich: 16 frische Prozesse (9.616 alte v1-Hashvergleiche) exakt mit historischem Oracle. Windows x64 selbstenthaltenes Paket (226 Manifestdateien, 19 Lizenz-/Notice-Dateien, x86-64 PE32+ AppHost) statisch aus verifiziertem ZIP geprüft; kein Windows-Runtime-Test auf Linux. Linux x64 (225 Manifestdateien) frisch entpackt ohne DOTNET_ROOT/SDK im PATH ausgeführt: Demo, tatsächlich geschriebene JSON, Check, Rules-Extraktion, Fortsetzung mit leeren Batches, Session und Verify bytegleich; vorhandene Datei bei erneutem Save nicht überschrieben. Paketmanifest referenziert den Code-Commit; Release-Tag enthält darüber hinaus diesen Nachweis. Beide Package-Archive per T09 verifiziert.

**Nachtrag 22.12.2026:** Nutzer bestätigte GitHub-Upload und v0.2.2 Windows-Ausgabe/Hashes exakt, 02.4 freigegeben ([Rückmeldung](../../../experiments/results/PHASE-024/windows-user-acceptance-023.txt)).
