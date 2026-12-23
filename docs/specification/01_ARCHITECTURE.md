# 01 – Architektur, Module und Abhängigkeiten

## Designprinzip: kleine deterministische Spielmaschine
Das Spiel ist eine einzelne logisch zusammenhängende World je Match (nicht pro Spieler). Mehrere unabhängige Instanzen dürfen in einem Prozess für Tests/Replay laufen. Die Simulation besitzt sämtliche autoritativen Daten. Session, Renderer, Dateihandling, Netzwerk und Plattformadapter besitzen jeweils ihren eigenen Zustand. Kein Zugriff auf Arch-Handles außerhalb der Simulation. Kein Allzweck-Framework, Service Locator oder Engine-in-Engine.

```mermaid
flowchart TD
    G[Godot Client / UI] --> S[Session]
    H[Headless CLI / Host] --> S
    N[Network adapter] --> S
    S --> P[Persistence]
    S --> SIM[Simulation]
    P --> SIM
    P --> R[Rules]
    SIM --> R
    SIM --> C[Core]
    R --> C
    P --> C
    S --> C
    G --> C
    SIM --> A[Arch storage internal]
```

Pfeile bedeuten erlaubte .NET-Projektreferenzen, nicht Laufzeitnachrichten. Entkopplung von Host/Netz geschieht via Session; in Phase 01 ruft Headless die Simulation direkt auf, solange Session noch nicht existiert. Client/Host dürfen notwendige Composition-Root-Referenzen zur Konstruktion besitzen, aber niemals interne Mutationspfade. Keine Rückreferenz von Simulation zu Persistence, Session, Godot, UI, Tools oder Netzwerk. Regeln hängen nicht von Simulation ab.

| Projekt | Erste Anlage | Aufgabe und Gepäck |
|---|---|---|
| SD2.Core | 01.1 | pure Value Types (EntityId, Tick, Fixed6, Position/Vec2), RNG, kleine Hash-/Result-Verträge; BCL |
| SD2.Simulation | 01.2 | internes Arch, World/Lifecycle/Komponenten, autoritative Tickpipeline; Core, später Rules; keine Netzwerk-/Datei-/Godot-APIs |
| SD2.Headless | 01.1 | CLI/Composition Root, erste Test-/Hash-Szenarien; Core, später Simulation/Session/Persistence |
| SD2.Tests | 01.1 | Unit-/Integrationstests, Test-Adapter für interne Invarianten; Core, später Simulation |
| SD2.Rules | 02.1 | unveränderliche Definitionen, registrierte Deskriptoren, Merge/Validierung/Export; Core und BCL |
| SD2.Persistence | 02.3 | JSON-DTO, Schema/Datei-/Safe I/O, Save/Replay/Restore über explizite Schnittstellen; Core, Rules, Simulation |
| SD2.Session | 02.2 zunächst lokal | Participant/Player Zuweisung, Tick/Batches/Clock/Pause; Core, Simulation, später Persistence |
| SD2.Client | 03 | Godot .NET, Read Models, Input, Kamera/LOD/UI/Audio; Core/Session (Composition Root bei Bedarf) |
| SD2.Network | 05 | Transport, Frames, Handshake, Lobby/Reliability; Core/Session; kein direkter Simulationswrite |
| SD2.ModApi | 07 (frühere interne Registry) | schmale versionierte Verträge für explizit registrierte Module; kein zweites ECS |
| SD2.Tools / SD2.Benchmarks | bei konkretem Bedarf | Headless Rules/Replay/Profiling/Editor-Integration; keine Referenz **in** Produktion |
| SD2.Platform.Steam | 09 optional | Build-/Lobby-/UGC-/Transportadapter; keine Abhängigkeit im Offline-Core |

Frühe Headless CLI und Host bleiben ein ausführbares Projekt, bis ein separater Server einen Nutzen hat. Read Models zuerst öffentliche immutable DTOs aus Simulation/Core, erst später separate Assembly bei Bedarf. Nicht jedes Gameplay-System ein Projekt.

```text
SupremeDefense2.sln             # klassische .sln (Godot export), ab 01
global.json                    # SDK 10.0.405 + latestPatch für Dev
Directory.Build.props          # produktive Projekte/tests; nicht unabsichtlich Spikes verändern
Directory.Packages.props       # bei mehreren aktiven Produktionsprojekten, Versionen zentral + Lockfiles
src/
  SD2.Core/
  SD2.Simulation/
    Entities/ Components/ Systems/ Commands/ World/ Diagnostics/
  SD2.Headless/
  ...                          # nur wenn jeweilige Phase beginnt
tests/SD2.Tests/
benchmarks/                    # später
content/                       # Regeln, Karten, lokalisierte Texte bei Bedarf
scripts/                       # build/test/run/package
experiments/                   # T01–T09 historische Spikes getrennt
docs/                          # Projektgedächtnis
licenses/                      # Drittanbietertexte
LICENSE / LICENSE-SCOPE.md
```

Konfiguration in src/tests begrenzen (z.B. scoped Directory.Build.props/Packages.props), damit die historischen Projektgraphen/Lockfiles nicht still verändert werden. Eine Root-Solution für Produktion und Tests, Godot-spezifische Export-Solution bei Bedarf. Keine Referenz von src auf experiments. Core und Simulation erhalten eigene project reference tests; Arch nur in SD2.Simulation. Kein C++-Port, keine implizite Übernahme aus altem Projekt.

## API- und State-Grenzen
- Session bietet z.B. Submit(request) → Receipt (angenommen/abgelehnt im Session-Layer, **nicht** Gameplay-Erfolg); Advance/Batches; Save später. Simulation bietet z.B. Step(CommandBatch) → StepResult, read-only Inspector/Frame/State-Dump sowie explizite Bootstrap-/Restore-Factories. Mutationen ausschließlich autoritative Tick-Phasen bzw. abgeschlossener Bootstrap/Restore. Kein öffentliches GetComponent ref, kein World-Handle nach außen.
- Commands sind typed Records/Data Payloads (keine Delegates, CLR-Type-Names oder rohe allmächtige ChangeComponent). Infrastruktur unterscheidet SessionAuth, GameplayPermission und ResourcePayer. Event-Consumer bekommt immutable Fachereignisse, nicht Schreibreferenzen. Automatisierung erzeugt denselben validierten Command.
- Regeln/Definitionen immutable je Match; Werte/Overrides im ECS oder versionierten World-Massendaten. Entity/Component-Registry ist Eigentum der World/Match-Config, nicht dynamisch während Step.
- Authoritative: Gameplaystate (inkl. Scheduler, IdAllocator, RNG, persistente Jobs/Timer, beeinflusste Statistiken, effektive Rules/Mod-/Simulationsidentität). Derived: nur wenn vollständig deterministisch rekonstruierbar (z.B. id->Arch map, ChildIndex, Spatial cache bei definierter Rebuild-Semantik). Session: Teilnehmer/Verbindungen, Mapping, ungefrorene Requests, Wall-Clock/Buffer, Pause. Presentation: Kamera, Selection, Frames, Animation, Sound, nicht spielrelevante Analyse. Keine Rückkopplung aus Presentation in Simulation außer regulärem Command.
- Data ownership: eine World single-writer auf Simulationsloop. Read Model kopiert/owned immutable (in 03 zunächst synchron), Rendering liest kein ECS; snapshots an Tick-Grenzen. Nebenläufigkeit später mit Ownership-Transfer via Buffer, klare Lifetime; niemals Game-State durch Task-Meldungszeit ändern.
- Laufzeitidentitäten trennen: Produktversion (Release/Repo-Tag), SimulationCompatibilityId (Version der Tick-/Zahl-/Codec-/Gameplay-Semantik, Build-Identität), FormatVersion je Dokumenttyp, ProtocolVersion für Session, RulesHash, SimModSetHash (geordnet, Inhalt). Kein Versionsvergleich nur via Produktversionsstring. Exakte Gleichheit als frühe Freigabepolitik, keine Migration stillschweigend. Inhalts-/Simulations-ID anhand definiertem Build-/Versionsmanifest; Commit dient Nachvollziehbarkeit, nicht Hash-Ersatz. Renderer und lokale Spracheinstellungen sind nicht simrelevant.

## Erweiterbarkeit ohne Überarchitektur
Ein Gebäude kann gleichzeitig HQ, Generator und Waffenplattform sein. Komponenten und deklarative Definitionsdaten entscheiden, welche Systeme es verarbeiten, nicht eine Fraktionsklasse mit Vererbung. Für neue Mechanismen tatsächliche Regeln/Systems/Commands hinzufügen und registrieren. Public Mod-API erst aus praktischen Erweiterungen ableiten; interne Interfaces können sich bis dahin ändern. Artefakt-/Deployment-Integration gemäß [T09](../development/release/BUILD_AND_DISTRIBUTION.md).

**02.2:** SD2.Session gegründet; referenziert Core, Rules (Composition Root) und Simulation. Kein Persistence/Transport/Godot/Arch-Nutzung oder Rückreferenz der Simulation; private Match-Ownership. [02.2](../development/implementation/PHASE_022_SESSION.md).

03.1: SD2.Presentation (engineunabhängiger Frame-Adapter, Szenario-Session und Render-Pipeline) referenziert SD2.Session; SD2.Client referenziert nur Presentation. Headless referenziert Presentation für direkte Testbatches, nicht Godot. Keine Rückabhängigkeit von Core/Rules/Simulation/Session/Persistence auf Darstellung. [03.1](../development/implementation/PHASE_031_CLIENT.md).
