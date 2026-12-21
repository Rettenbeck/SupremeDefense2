# Phase 02.1 – Rules Foundation (v0.2.0)

Stand 20.12.2026. Nutzer hat 01.4 unter Windows erfolgreich geprüft und 02.1 freigegeben. Scope: produktive, immutable Rules-Registry, eingebettete Defaults, strikter Import/Export, explizite Patch-Reihenfolge, Hash und tatsächliche ECS-Instanziierung. Kein neues Gameplay, keine Session, kein Save/Replay, keine Aktivierung externer Mod-DLLs, kein Editor, keine Karte oder Grafik.

## Architektur und Format

SD2.Rules hängt lediglich von SD2.Core/BCL ab. SD2.Simulation konsumiert eine immutable RulesPackage; SD2.Headless kombiniert beides. Keine Godot-/Arch-Abhängigkeit in Rules. Standard-JSON und strukturelles Draft-2020-12-Schema sind EmbeddedResource; Dateien im Source-Repo sind editierbar, aber zur Laufzeit nicht notwendig. SD2.Rules definiert stabile typisierte DefinitionId (ASCII lowercase namespace:name, maximal 96 Zeichen), eingefrorene Definitionen mit geordneten Child-Referenzen und expliziter interner ComponentRegistry (core:kind, core:position, core:motion). Unbekannte Typen/Felder und fehlende Referenzen sind Fehler. Keine automatische DLL-Discovery oder Reflection-Deserialisierung.

Basis ist ein vollständiges Dokument mit schemaVersion=1, id und entities. Externe Basis ersetzt Defaults vollständig. Bis zu 32 Teilpatches in expliziter Reihenfolge: verschachtelte Objekte rekursiv mergen, Arrays und Skalare vollständig ersetzen, null löscht Key. Root-id/schemaVersion nicht patchbar. Nach sämtlichen Patches referenz- und typvalidieren, normalisieren; Zwischenstände dürfen temporär unvollständig sein. Keine implizite alphabetische Sortierung der Patchliste, kein stiller Default-Fallback. Canonical Rules JSON ist UTF-8 kompakt, ordinal geordnete Schlüssel, Arrayreihenfolge bleibt erhalten, Fixed6 normierte Decimalstrings; SHA-256 darüber identifiziert effektive Daten, nicht Pfad, Herkunft oder Patchliste. Pretty-Export ist verlustfrei importierbar. Der Schemaexport beschreibt Struktur; typed Validator ist maßgeblich für Referenzen, exakte Zahlenbereiche, Zyklen und Limits. Provenance-Diff/Editor und zusätzliche Typen nach konkretem Bedarf.

StrictJson lehnt doppelte (auch escaped) Keys, ungültiges UTF-8, Kommentare, trailing commas und nichtkanonische/unsichere JSON-Zahlentokens ab; kleine Integer bis +/- (2^53-1), Fixed6 exakte Strings mit max. 6 Nachkommastellen und Int64-Raw-Bereich. 4 MiB pro Eingabe bzw. effektivem/normalisiertem Paket, Tiefe 48, 4096 Definitionen, 256 Children pro Definition, Referenztiefe 64, expandierte Definition maximal 10.000 Nodes und Diagnose-Bootstrap insgesamt maximal 10.000 Entities. Diese Schutzlimits sind reversible technische Entscheidungen, keine Kartengrößen-/Einheitenlimits im Gameplay. Regeln können keine beliebigen Programme ausführen. Fehlercode, Dokumentquelle, JSON-Pointer. Keine komplette JSON-Schema-Engine im Produkt, kein allgemeines Sicherheitsversprechen.

SimulationMatch.StartFromRules instanziiert Root-Definitionen und Child-Definitionen deterministisch preorder in Eingabereihenfolge, validiert Expansion/Relationen vor World-Restore; erzeugt stabile IDs, Typen und eigene veränderliche ECS-Komponenten. DefinitionId bleibt im Runtime-Identity-Component und immutable Frame erhalten. Parent = strukturelle Zugehörigkeit, Child-Ownership inherited; Root-Owner/Team explizit, kein impliziter lokaler Transform. Position-Override nur für Roots. Bewegungsrest und mutable Position sind pro Instanz separat, auch bei gleicher Definition. Kein Runtime-Mutieren des RulesPackage. Rules-basierte Matches akzeptieren derzeit nur leere externe Tickbatches; alte Marker-Sample-Commands sind nicht generische Rules-Commands. Legacy-Start ohne Rules darf keine Definitionreferenz angeben.

State-Hash für Rules-Matches: schema 2 / sd2.rules.tick.v2, RulesHash als Feld im Header, sd2.definition.id in kanonischer Entity-Komponentenordnung. Bestehende Rules-lose 01.x-Fixtures bleiben exakt schema 1 / sd2.foundation.tick.v1. Unterschiedliche Rules oder Definition-IDs können trotz gleichen dynamischen Komponenten unterschiedliche State-Hashes ergeben. Noch keine Mod-Identity oder persistierbare State-Envelope; keine Rückwärtskompatibilitätszusage für zukünftige Files.

## CLI und Beispiele

Mit dem entpackten Win-x64-Headless-Paket Run Demo.cmd oder PowerShell:

```powershell
.\SD2.Headless.exe --rules-demo
.\SD2.Headless.exe --rules-export rules.json
.\SD2.Headless.exe --rules-schema rules.schema.json
.\SD2.Headless.exe --rules-export effective.json --base rules.json --patch RulesExamples\patch-a.json --patch RulesExamples\patch-b.json
.\SD2.Headless.exe --rules-check --base effective.json
.\SD2.Headless.exe --rules-run core:fixture_agent --base effective.json
```

Ohne --base werden Defaults verwendet; --base muss vor --patch stehen. Export-Ziel muss neu sein (kein Überschreiben); bei Wiederholung neuen Namen wählen. Export ist noch kein crash-sicheres Staging. Sample-Dateien dienen dem Experimentieren, Demo verwendet ihre eingebetteten Kopien. --rules-run erzeugt eine einzelne Root-Definition inkl. Children, 30 leere Ticks, Position/Statehash; kein Lade-/Saveformat. --validate bleibt der 01.4-Lasttest.

A setzt Agent-vx auf 2.5, ersetzt Child-Array und entfernt core:fixture_unused. B setzt vx auf 3.25, ergänzt lab:secondary_weapon und ersetzt das Child-Array. A→B vs B→A ergibt unterschiedliche Rules-Hashes. Defaults 6 Definitionen; A→B ebenfalls 6 (eine entfernt, eine hinzugefügt), 2 statt 1 Child am Beispiel-Tower. Probe benennt Team/Player/Tower/Weapon/Agent, aber enthält keine Schadensmechanik. Agent startet X=100; nach 30 Ticks Default X=101.000001, A→B X=103.25, zweite Instanz X=113.25. Exports mit Neuimport reproduzieren 31/31 Tickhashes.

## Gating und Ergebnisse

| Gate | Kriterium | Lokaler Nachweis |
|---|---|---|
| R01 | eingebettete vollständige Defaults, Schema/Export/Reimport | Debug/Release, CLI in frischen Prozessen, JSON-Schema-Oracle |
| R02 | ordered merge, arrays replace/null delete, Add/Remove | A/B, B/A; typed Tests |
| R03 | strict UTF8/JSON, duplicate/unknown fields/type/reference/cycle/overflow, Schutzlimits | Negativtests im Rules-/CLI-Testset |
| R04 | kanonische immutable Registry/Hash, unabhängiger Oracle | Python vergleicht 3 Rules- und 2 State-Hashes; Schema 4 Dokumente |
| R05 | reale ECS-Child-Expansion, unabhängige Instanzen, Hash bindet effektive Rules + Definition | produktiver Match, 31/31 Roundtrip-Ticks; Definition-Identity-Diff |
| R06 | keine Regression/Release | 164/164 xUnit je Debug/Release, 118 Alt-Tests enthalten, CLI 01.x bytegleich; T08/T09 und Auslieferung siehe Evidenz unten |

[Nachweisdateien](../../../experiments/results/PHASE-021/) einschließlich Demo, Export, unabhängigem Python-Oracle und Testlogs. Nutzer-Windows-Abnahme v0.2.0 separat, keine allgemeine Plattformgarantie.

## Nächster Schritt

02.2 / v0.2.1: lokale Session, Teilnehmer/Spieler trennen, gemeinsame typed command pipeline, permission/cost/planning mit kleiner Testfixture, Pause an Tickgrenze. Nicht vorziehen: 02.3 Snapshot/Restore, 02.4 Replay, Mods, Gameplay, Editor.

Historische T08-Regression Release: 42/42 bestanden, 0 fehlgeschlagen/übersprungen. T09 Archive-Selftest: 5 absichtliche Negativarchive abgelehnt, reproduzierbar bei gleichen Inputs, Projekt-Lizenz/Notice vorhanden; Dependency-Audit 33 Paketidentitäten. Alle nicht-Projekt-Paketeinträge in 29 bisherigen Lockfiles exakt unverändert, drei zusätzliche Rules-Lockfiles ohne Fremdpakete.

## Release- und Regressionsnachweise

16 frische CLI-Prozesse (Debug/Release, Seeds 42/99, forward/reverse, je zweimal): 9.616 alte Tick-Hashvergleiche mit unabhängigem Oracle, alle identisch. Win-x64 und Linux-x64 mit SDK 10.0.405, Runtime 10.0.16, locked restore + self-contained publish aus Implementierungscommit 5e8bf65. ZIP-Manifestprüfung 223 bzw. 222 Dateien; PE32+ bzw. ELF64, je 19 Dateien unter LICENSES. Native Linux-Ausführung aus entpacktem ZIP ohne SDK-Pfad: Demo/CLI/Verify bytegleich, Demo auch bei temporär entferntem externen RulesExamples-Ordner, Ausgabe 0.2.0. Fehlende explizite Basis abgelehnt. Windows nur statisch geprüft; Benutzer-Smoke angefragt. Source-Tag enthält darüber hinaus diesen Nachweiscommit, keine weiteren Codeänderungen. Die Hashes und Paketmanifeste stehen in [PHASE-021](../../../experiments/results/PHASE-021/).

Ein ergänzender 01.4-Last-Smoke aus dem Linux-Paket (kein kontrollierter Vorher/Nachher-Benchmark): 90 Warmup + 300 Mess-Ticks pro Größe, alte final/chain hashes identisch. 1k p50/p95/p99 1,25/3,85/14,70 ms, max 91,61 ms (ein Tick über Budget), 215.373 B/Tick; 10k 6,26/10,98/15,44 ms, max 20,78 ms, 0/300 über 33,33 ms, 1.981.323 B/Tick. Gegenüber 01.4 ungefähr 80 kB mehr Allokation/Tick bei 10k (zusätzliches Definition-Feld in Entity-DTOs, keine neue Messreihe zur Kausalität). Nur synthetische Alt-Fixture, nicht Rules-Gameplaylast, keine Performancegarantie.

## Nutzerabnahme (21.12.2026)

**Windows-Rückmeldung 21.12.2026:** Nutzer bestätigte v0.2.0 Demo-Ausgabe inklusive aller Hashes exakt. Die initiale PowerShell-Pfadfrage (Quellcode- statt EXE-Verzeichnis) wurde durch Wechsel ins kompilierte Programmverzeichnis gelöst; eigene Rules-Befehle getestet, keine Probleme entdeckt. 02.2 ausdrücklich freigegeben; keine vollständige Plattformmatrix.
