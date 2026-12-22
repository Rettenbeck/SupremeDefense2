# Phase 02.4 – Replay (v0.2.3)

Stand 22.12.2026. Nutzer hat GitHub-Veröffentlichung und v0.2.2 Windows-Demo (inkl. Hashes) bestätigt, 02.4 freigegeben ([Rückmeldung](../../../experiments/results/PHASE-024/windows-user-acceptance-023.txt)). Dies schließt die lokalen technischen Phase-02-Gates ab; Windows-Abnahme dieser Version bleibt offen.

## Akzeptanzziele

| ID | Ziel | Nachweis |
|---|---|---|
| P01 | Vollständiger unveränderlicher Replay-Start aus beliebiger gesunder Tickgrenze | Snapshot v1 unverändert, Tick 0 und geladen Tick 217, drei bisherige Simulation-Kompatibilitäten |
| P02 | Sealed canonical batches, deterministische Sequenz, leere Ticks, Gameplay-Reject | ReplayRecorder konsumiert das echte SessionAdvance.Batch/Result; nicht ausgeführte Eingaben oder Pause nicht aufgezeichnet |
| P03 | Replay durch produktive Simulation, Hash pro Grenze | 601/601 Full und 384/384 Save-Start, gleicher State bei 600 und exakt gleicher Suffix |
| P04 | Explizite Command-Codecs/Versionen, striktes lesbares JSON | 3 Commandtypen, unbekannte/fehlende Felder, inkompatible Commands, Sequence, Ticklücken, Endtick, Snapshot-Kontrakt; kein Reflection-Deserialize |
| P05 | Fresh-process Wiedergabe / Debug | vier neue Prozesse Debug/Release, 1970 Vergleiche mit unabhängigem Python-Oracle; geändertes Command bricht bei Tick 218 mit erwartetem/tatsächlichem Hash ab |
| P06 | Regeln extrahieren, ohne Replay auszuführen; sicherer lokaler Save | gleicher RulesHash; Extraktion auch bei unbekannter Sim-/Command-/Modversion im bekannten Envelope; staged Schreiben, kein CLI-Overwrite |
| P07 | Regression, Dokumentation, ZIP, GitHub | alte CLI-Ausgaben bytegleich, neue xUnit- und historische Tests, verifizierte Archive/Repo |

Nichtziele: Replay-Viewer/GUI, Seek/Takeover/Branching, Checkpoint-Index/Streaming, Kompression, Replay-Moderation oder Authentizität, Netzwerkprotokoll, echte Mods, Save-Migrationen, konkretes Tower-Defense-Gameplay.

## Implementierung

- SD2.Persistence erhält ReplayLog (immutable Start+Entries), ReplayRecorder (ein Thread; Append einer tatsächlich committed StepResult plus exaktem sealed CommandBatch), ReplayPlayer.Verify (frische World, nur produktives SimulationMatch.Step), ReplayCodec und ReplayFiles. Keine neuen NuGet-/Projektabhängigkeiten oder Simulationssysteme; CanonicalState v1/v2/v3 bytegleich. Die Recorder-Integration liegt beim Session-Aufrufer, nicht als verdeckter Side Effect in LocalSession.
- Start-Checkpoint exakt wie 02.3, einschließlich Definitionsdaten, Modmanifest, ECS, Wallets, RNG, interner PendingEchos und Allocator. Ein Replay kann bewusst mitten in einem Spiel beginnen; die früheren Commands werden dann nicht benötigt.
- Ein Eintrag je committed Tick, auch wenn keine Commands vorhanden sind. Nur versiegelte Batches; keine Submission-IDs, Teilnehmer, Wall-Time, Pause oder alte ungefrorene Requests. Gameplay-Reject bleibt als Input erhalten, Receipts werden bei Wiedergabe neu berechnet. Ordnung = tickgebunden, Sequence strikt aufsteigend/nonzero (nicht zwingend lückenlos auf Sim-Ebene; LocalSession vergibt lückenlos). Keine implizite Sortierung. Ein zusätzlicher declared endTick erkennt fehlendes Ende.
- Playback traversiert die vollständige Timeline einmal, prüft start StateHash über Restore, prüft jeden resultierenden Hash unmittelbar vor dem nächsten Tick. Bei Abweichung ReplayException mit erstem Tick, erwartetem/tatsächlichem StateHash; World disposed, keine Mutation einer bestehenden Session. Ergebnis: FinalCheckpoint, Zahl validierter Grenzen, SHA256 über Konkatenation binärer StateHash-Werte inkl. Start, Anzahl Commands/Reject/SystemReceipts. Keine Receipt-Hashes, keine Signatur: unterschiedliche Inputs mit exakt gleichem State sind allein durch StateHash nicht unterscheidbar. Ein bewusst umgeschriebener vollständiger konsistenter Replay ist nicht authentifiziert.
- ReplayCodec.Decode validiert Container, den Restore des Start-Snapshots und die statische Timeline. Vollständige dynamische Verifikation separat durch ReplayPlayer.Verify. ReplayFiles.Save verifiziert vor Schreiben, nutzbarer Reader muss auch selbst verifizieren. JSON-DOM, Schutzlimits 64 MiB/64 JSON-Nesting, 250.000 Ticks, 1024 Commands/Tick, 1 Mio Commands/Replay; 30 TPS ~2h19min bei 250k Ticks, wir können das Limit später anhand integrierter Lastprofile anpassen. Speicherbedarf/Dateigröße bisher nur Fixture, keine Langzeit- oder Performanzgarantie. Staging wie Snapshot (Flush, Move, keine Crash-Durability-Garantie), CLI ausschließlich neue Dateien.
- ReplayCodec.ExtractRules prüft JSON/Envelope und über SnapshotCodec.ExtractRules eingebettetes RulesPackage/Hash, interpretiert die Commands und den autoritativen Start-State bewusst nicht. Nichtleeres Modmanifest oder unbekannte Kompatibilität blockiert echte Ausführung; Extraktion ist dennoch möglich. Legacy v1 ohne Rules ist nur Diagnose.

## Wire v1

Top-level exakt kind: "sd2.replay", formatVersion: 1, start: vollständiges Snapshot-v1-Objekt, endTick: kanonischer UInt64-Dezimalstring, ticks: Array in zeitlicher Reihenfolge. Jeder Tick: tick (UInt64-String), commands (Array), stateHash (64 lowercase Hex). Kein Tick überspringen, auch nicht im Leerlauf. EndTick = Starttick + Anzahl Einträge; bei leerem Replay Starttick. Command: type, version: 1, sequence (UInt32 als sicherer JSON-Integer), actingPlayer/source (UInt64-Strings; ungültige oder nicht lebende IDs sind ggf. Gameplay-Reject und werden nicht vorab ausgefiltert). Zusätzliche Felder:

| type | Felder | Kompatibilität |
|---|---|---|
| sd2.deploy-definition | offsetX, offsetY (Fixed6-Strings) | sd2.commands.tick.v3 |
| sd2.deploy-marker | offsetX, offsetY, emitEcho (bool) | sd2.foundation.tick.v1 |
| sd2.remove-marker | keine | sd2.foundation.tick.v1 |

sd2.rules.tick.v2 unterstützt nur leere Batches. JSON-Parser wie 02.3: strict UTF-8 (+ optionale BOM), keine doppelten Schlüssel, unbekannte Felder, unsichere Zahlen, Kommentare oder trailing commas. Native CLR-Typen werden nie aus der Datei aktiviert. Vollständige Beispiele [Full](../../../experiments/results/PHASE-024/replay-full.json), [Save-Start](../../../experiments/results/PHASE-024/replay-suffix.json).

## Praktischer CLI-Test (Windows)

Im entpackten Win-x64-Programmverzeichnis:

```powershell
.\SD2.Headless.exe --replay-demo
.\SD2.Headless.exe --replay-demo replay.json
.\SD2.Headless.exe --replay-demo --from-save suffix.json
.\SD2.Headless.exe --replay-check replay.json
.\SD2.Headless.exe --replay-check suffix.json
.\SD2.Headless.exe --replay-extract-rules replay.json extracted.json
.\SD2.Headless.exe --rules-check --base extracted.json
.\SD2.Headless.exe --replay-chain replay.json
```

Der erste Befehl erzeugt keine Datei. Die zwei Record-Befehle erzeugen jeweils eine eigenständig abspielbare Datei (neuer Name erforderlich). Check berechnet unabhängig alle Ticks, Chain gibt die bestätigte Liste von Tick und Hash plus ChainHash aus. Das ist noch kein grafisches Replay. Das Fixture entspricht dem erwarteten 02.3 Zeitverlauf, enthält aber tatsächliche Replay-Logs. Drei Inputs nach Restore, davon einer Gameplay-Reject; 595 bzw. 380 leere Ticks. Wenn z.B. beim Command in Tick 218 offsetX von "0" auf "1" geändert wird, scheitert Check exakt bei Tick 218. Bei absichtlich malformatiertem JSON oder fehlenden Ticks greift die frühere Validierung. [Erwartete Demo](../../../experiments/results/PHASE-024/demo-Release.txt).

## Nächster Schritt

03.1 / v0.3.0 – produktiver Godot-Client mit tatsächlicher Session/Read Model (keine parallele Toy-Simulation), Strategic Zoom, Darstellung und Headless/Client Hashvergleich. Gameplay/Steuerung stufenweise in 03.2 und 04. Keine Phase 03 vorgezogen.

## Gemessene Evidenz

296 xUnit-Testfälle je Debug und Release (39 hinzugekommen), alle bestanden. T08 volle historische Regression: 42 bestanden/0 Fehler/0 Skip. Vier neue Prozesse (zwei Konfigurationen, zwei Replay-Dateien) 1970 Grenzen mit stdlib-Python-Oracle (wiederverwendete unabhängige 02.3 State-Codierung plus Wire-Command-Prüfung), vollständige Hashlisten gespeichert. Absichtlich geänderter Offset im Command bei Tick 218 → erster StateHashMismatch bei 218 (beide Hashes siehe tampered-reject.txt). 16 alte Prozesse/9616 alte Hashvergleiche nach 01.4; --snapshot-demo, --session-demo, --rules-demo, --verify bytegleich mit 02.3; T09 Selftest/Notice/Audit bestanden, keine neuen externen Paketversionen. Ergebnisse unter [PHASE-024](../../../experiments/results/PHASE-024/).

Die finalen Headless-Archive wurden mit T09 gebaut und vollständig verifiziert (Win x64: 226 Payload-Dateien, Linux x64: 225). Entpackt unter Linux ohne SDK-Umgebung: alle Replay-Ausgaben und erzeugten JSON-Dateien bytegleich zur Projekt-Demo; Überschreiben verweigert, Original unverändert; manipuliertes Replay bei Tick 218 abgewiesen. Windows: PE-Dateien und komplette Archivintegrität geprüft, Start auf echtem Windows noch durch den Projektpartner offen. Details in standalone-checks.txt und Paketmanifesten.
