# T02 – ECS-Evaluierung

**Stand 18.12.2026 · Phase 00.3.1 · Empfehlung: Arch 3.2.0 als erste Produktionsbasis, vor Freigabe mit Projektinhaber abstimmen.** REQ-ECS-001–005, REQ-SIM-001–006, REQ-MOD-001–004, REQ-SAVE-001/002, REQ-PERF-001/002.

Unsere Priorität ist nicht „schnellstes ECS in einem Microbenchmark“, sondern stabile, deterministische und modifizierbare State-Verwaltung. Jede Bibliothek braucht SD2-Domänenregeln für Parent, Ownership, Entity-IDs, Events, Snapshots/Rules und Systems. Ein ECS allein liefert kein deterministisches Spiel.

## Quellen und getestete Versionen (18.12.2026)

| Kandidat | Verifizierte Version / Lizenzangabe | Architektur |
|---|---|---|
| [Arch](https://www.nuget.org/packages/Arch/3.2.0), [Repo](https://github.com/genaray/Arch), [Docs](https://arch-ecs.gitbook.io/arch) | 3.2.0 (04.12.2026), Apache-2.0, .NET 10 Assembly im Paket | Archetypes/Chunks, gewöhnliche Struct-/Class-Komponenten, generische und untypisierte API, optionale Erweiterungen |
| [Friflo.Engine.ECS](https://www.nuget.org/packages/Friflo.Engine.ECS/3.6.0), [Repo](https://github.com/friflo/Friflo.Engine.ECS), [Docs](https://friflo.gitbook.io/friflo.engine.ecs) | 3.6.0 (stabil, neuere Prerelease gesichtet), MIT | C# Archetypes, Hierarchie/Relations, JSON und Engine-Schema/Component Interfaces |
| [Flecs.NET.Release](https://www.nuget.org/packages/Flecs.NET.Release/4.0.3), [Repo](https://github.com/BeanCheeseBurrito/Flecs.NET), [Releases](https://github.com/BeanCheeseBurrito/Flecs.NET/releases) | 4.0.3, MIT laut Wrapper-Repo, neuere Prereleases nicht gewählt | native Flecs C-Engine + C# Wrapper, Beziehungen/Queries, plattformspezifische native Pakete |
| SimpleColumns | eigener Probe-Code, SD2-Lizenz noch offen | einfache typisierte Dictionary-Spalten (kein vollständiges Eigen-ECS) |

Friflo-Komponentenbegrenzung: [Entity-Dokumentation](https://friflo.gitbook.io/friflo.engine.ecs/documentation/entity) nennt 256 Typen. Das wurde in diesem Spike nicht numerisch ausgetestet. Ältere/neuere Releaseversionen und konkrete Transitivlizenzen bei Produktionsfreigabe verifizieren. Keine der Vendor-Leistungsangaben wurde als eigenes Messergebnis übernommen.

## Reproduzierbares Experiment

Code [T02.Ecs](../../../experiments/README.md), separate Mod-DLL T02.Mod; Restore exakt gepinnter Pakete und Lockfiles. Linux x64, Debian 13, .NET SDK 10.0.405, Runtime 10.0.16, Release/JIT single-thread, 9 vom Prozess gemeldete logische CPUs; CPU-Modell/RAM-Quota nicht ermittelbar, geteilte Umgebung. Keine Windows-Obergrenze. Nicht BenchmarkDotNet, keine statistische Signifikanz.

- 17.509 Entities: 10.000 bewegliche Gegner, 5.000 Projektile, 1.000 Türme, 1.500 Waffen, 8 Player, 1 Team. Stabile Spiel-ID/Kind/Owner/Parent als Meta-Komponente, Positions- und Geschwindigkeitskomponenten für Bewegung, optional Status als strukturelle Änderung.
- Jeder Tick: Integer-Movement-Query für 15.000 bewegliche Entities; 100 Projectile-Despawn/New-IDs, 100 Status-Set/Remove (Betroffene wechseln, nach 100 Ticks Statusrichtung wechselt). Keine gegenseitige Beeinflussung der Bewegungsupdates.
- Zwei Worlds initial einmal vorwärts, einmal rückwärts aufgebaut. Hash aus nach stabiler ID sortierten Rows. Gleichheit initial und nach 60 Ticks prüfen; Snapshot-JSON in ein drittes World laden, Hash und 50 weitere Ticks prüfen. Manuelle Ownership-Übertragung eines Turms, Child-Waffen anhand Parent entfernen, Projektile bleiben. Das ist beispielhafte Domänenlogik, nicht automatisch mit Vendor-Relations/Lifecycle umgesetzt.
- Separates World für Timing, 60 Warmup-Ticks, 300 Mess-Ticks. Drei vollständige Prozesse jeweils alle vier Kandidaten gleich geordnet. Zeiten und Allokationen pro Tick (nur aktueller verwalteter Thread, KEIN vollständiges RAM-/Native-Memory-Maß). Kein Snapshot/Hash im gemessenen Tick. Alle Hashes und Roundtrips stimmen überein; native Query-Reihenfolge ist in allen Fällen bei zwei verschiedenen Einfügesequenzen beobachtbar verschieden.
- Snapshot ist eine gemeinsame, bewusst kleine DTO-Serialisierung unter System.Text.Json, keine interne ECS-Weltserialisierung, kein vollständiger SD2-Game-State oder Allocator/RNG, keine Save-/Replay-Kompatibilitätsgarantie.

## Ergebnisse

Drei Messläufe; angegeben Median der jeweiligen Lauf-Mediane und Median der jeweiligen p95/p99 (Millisekunden). Verwaltete Allokation pro Tick: in drei Läufen gleich. Zeiten und Allocations stammen aus dem konkreten Probe-Code, nicht optimiert für jedes Framework.

| Kandidat | Median ms | p95 ms | p99 ms | managed B/Tick |
|---|---:|---:|---:|---:|
| SimpleColumns | 0,197 | 0,263 | 0,394 | 1168 |
| Arch | 0,243 | 0,295 | 0,425 | 1008 |
| Friflo | 0,155 | 0,215 | 0,252 | 2621 |
| Flecs.NET | 0,167 | 0,207 | 0,253 | 0 |

Rohdaten: [Lauf 1](../../../experiments/results/T02-run-1.txt), [Lauf 2](../../../experiments/results/T02-run-2.txt), [Lauf 3](../../../experiments/results/T02-run-3.txt). In keinem Lauf Gen0-Collection im Timing-Zeitfenster. Friflo p99 in Lauf 1 bei 1,871 ms (Jitter; keine stabile Rangfolge). 0 B bei Flecs meint gemessene managed Thread-Allokation, nicht 0 tatsächlicher Speicherbedarf. Alle Kandidaten haben identischen finalen kanonischen Hash C992E8C0E7B19FC41054138A7C1EC141821D5F775247C0CFBB61ED9D186B6EDE.

Der 30-TPS-Zielkorridor hat rechnerisch ~33,33 ms/Tick. Der kleine Test beansprucht davon nur einen kleinen Teil, aber fehlen Pathfinding, Range Queries, Zielwahl, Geschosskollision, Buffs/Auras, Wirtschaft, Commands, Ressourcen, Net, Rendering, StateHash pro Intervall und Kartenlast. Keine Aussage, dass 4096²/10k in einem echten Match erreichbar sind. Keine Aussage, eine Bibliothek sei allgemein schneller als eine andere. Speicherpeak/GC/Multithreading/Native-Interop unter echter Last nicht ausreichend gemessen. Baseline-Dictionaries sind keine generische ECS-Implementierung, die Arbeit für Query-API/Lifecycle/Mods wäre zusätzlich.

## Praktischer Mod-Komponententest

Separat kompiliertes T02.Mod.dll mit eigener ModCounter-Struct, nicht als Compile-Time-Referenz der Probe; AssemblyLoadContext.Default.LoadFromAssemblyPath lädt sie vor oder nach World-/Schema-Initialisierung, jeweils frischer Prozess. Reflection macht generische Operationen möglich; Arch verwendet zusätzlich untypisiertes Add; prüfen auf Vorhandensein und Wert 73. Ergebnis [Rohdaten](../../../experiments/results/T02-mod.txt):

| Kandidat | DLL vor World-Erzeugung | DLL nach erster Component |
|---|---|---|
| Arch | erfolgreich | erfolgreich |
| Friflo | erfolgreich | abgelehnt: IComponent type not found |
| Flecs.NET | erfolgreich | erfolgreich |

Friflo-Schema-Ermittlung beobachtbar bei Erstzugriff. Für uns wäre gezieltes **Preloading** aller Mods vor Matchstart grundsätzlich ausreichend; kein Hot Reload erforderlich. Allerdings ist registrierbare, offene Komponentenwelt eine wichtige Eigenschaft. Der fest dokumentierte Typgrenzwert und die Freeze-Semantik erschweren künftig sehr umfangreiche Modsammlungen. Kein vollständiger Assembly-Isolation-, Mod-Unload-, Mod-Serialisierungs-, deterministischer Registry- oder Harmony-Test. In SD2 Modsets trotzdem beim Start fixieren, späte Registrierung nicht als offizielles Hot-Reload-Feature.

## Entscheidungsvorschlag

**Arch 3.2.0** als reine Storage-/Query-Schicht im Core. Gründe: ausreichendes Ergebnis im einfachen Vergleich, native .NET-10-Auswahl, einfache Structs ohne erzwungenes Vendor-Interface, gemessene dynamische Komponentenaufnahme, keine native ECS-Bibliothek zu verteilen, schmaler Kern. T01-Integration CLI/Godot mit Arch ebenfalls tatsächlich getestet. Friflo ist sinnvoller zweiter Kandidat, falls mit vorab eingefrorenem Schema und Typgrenze ausreichend; komfortable Beziehungen/JSON sind interessant, aber wir wollen ohnehin eigene Semantik. Flecs.NET ist leistungsfähig und flexibel, bringt allerdings native Runtime-/RID-Abhängigkeiten und zusätzlichen Debug-/Distribution-/Interop-Aufwand. Eigen-ECS erst wenn Arch nachweislich eine Kernanforderung nicht erfüllen kann, nicht aus Prinzip.

### Architekturkonsequenz

- Externe Spiel-ID (z. B. monotonie-basierter 64-Bit-Key; genauer Typ T03) von Arch.Entity-Handle trennen. Handle nur im Speicher, keine Save-/Netzwerk-/Rules-Referenz. Stabile bidirektionale Map, keine verwaisten IDs, Allocator-State im Snapshot. Wiederaufbau zweiphasig: Entities/IDs anlegen, Referenzen/Komponenten validiert einfügen, Caches rebuilden.
- Parent/Owner/Team/Source/Target explizit SD2-Komponenten. Parent nur strukturell, keine implizite Ownership, keine automatischen cascades durch Bibliothek voraussetzen; definierter Lifecycle und Query-Indexierung. Source-Daten fliegender Projektile nicht von Löschung des Turms abhängig.
- Kernsysteme dürfen schnelle native Queries für order-unabhängige Operationen nutzen. Bei Konflikten (Kostenausgabe, Kollisionspriorität, Last-Hit, Eventtrigger) sammeln und nach Tick/System/Entity/Sequence sortiert anwenden. Kein globaler Sortierzwang pro reinem Update. Hash/Serialization strikt kanonisch. Bibliothek liefert keine Garantie für Reihenfolge.
- Mod-Typen in kontrollierter Registry (namespaced ID → Type/Codec/System). Vor Matchstart festgeschrieben, keine numerische ID aus Registrier-/Reflection-Order. Validierung und Schema bei T05. DLL-Trusted-Mods; nicht aus Save automatisch laden. Regeln und State unabhängig von Vendor-Objektgraph.
- Keine universelle Wrapper-API, die jede Arch-Funktion dupliziert. Domänenfunktionen (Spawn, Remove, Transfer, Commands), stabile IDs, Typ-Registry, ReadViews und persistence bilden natürliche Grenzen; Hot-Path-Systeme können gezielt Arch verwenden. Ein Vendorwechsel bedeutet Aufwand im Core, aber nicht in Save-/Rule-Format oder Frontend.
- Archetype fragmentation durch Tags/Buffs messen; echte Buffs als selbständige Entities bzw. kompakte Scope-Daten. Spatial Index und Flow Fields als separate Datenstrukturen. Parallelisierung erst nach T03 und stabiler Workload.

Noch offen: Speicherpeak und realer Combat-/Pathing-/Snapshot-Lasttest, Windows-/Godot-Export, vollständiger Register/Codec-Spike für Modkomponenten, ID/Lifecycle/Hashformat, API- und Lizenzentscheidungen. Die Empfehlung wurde vom Nutzer nach v0.0.1 bestätigt; Gates wie oben offen. Siehe [ADR 0002](../../adr/0002-ecs-storage.md).
