# T08 – Test- und Benchmark-Infrastruktur

19.12.2026 · Phase 00.3.4 · REQ-TEST-001–002, REQ-SIM-006, REQ-PERF-002. Evaluierung und lokal ausführbare Infrastruktur, kein eingerichteter CI-Dienst.

## Umfang
- Ein plattformneutraler .NET CLI-Harness als gemeinsame technische Regression über T01–T07, keine PowerShell-Pflicht. Restore locked, Build, neue Prozesse, Exit-Code und Marker/Hash-/Dateiprüfungen. Godot optional, explizit Skip; CLI Debug/Release, Godot Debug.
- JSON und JUnit XML Reports mit Status und Dauer, stdout/stderr in eigenen Logs, begrenzte Prozesslaufzeit mit Prozessbaum-Abbruch, keine Shell-Injektion (ArgumentList).
- Selftest des Runners: Erfolg, Exitcode 9 trotz PASS-Marker, Exitcode 0 ohne Marker, absichtlich blockierter Prozess mit Timeout. Negative/erwartete Mod-/Desync-Fälle behalten feste Assertions, als bestanden nur wenn das erwartete Ergebnis tatsächlich eintritt.
- Reproduzierbare Release-CPU-Matrix in frischem Prozess, CSV-Rohdaten + JSON mit p50/p95/p99/min/max/mean, allokationen, RAM-Snapshot, Statehash, Seed/Viewport/Umgebung. Kein GPU-Benchmark, keine Performance-Grenzwerte.

## Kandidaten / Entscheidung
xUnit.net, NUnit, MSTest sind geeignete Frameworks für spätere Unit- und komponentenbezogene Tests, VSTest bzw. Microsoft.Testing.Platform verschiedene Runner. Im bestehenden Repo sind T01–T06 voneinander getrennte CLI-/Godot-/Mod-Prozesse, nicht unit-test-Projekte; für diese Fälle ist ein schlanker dependency-freier .NET Prozess-Harness direkt geeignet, ohne alle bisherigen Probes umzubauen. Kein behaupteter Vergleich ausgeführter xUnit-/NUnit-/MSTest-Builds; diese Frameworks wurden konzeptionell abgeglichen. In 01 für Produkt-Unit-/Property-Tests **xUnit als Kandidat**, Package-/Runner-Version erst am konkreten Projekt verifizieren/pinnen, kein endgültiger Frameworkentscheid. Integration/End-to-end/Replay weiter über separate Prozesse. BenchmarkDotNet als Kandidat für eng isolierte managed Methoden (Pilot, Warmup, wiederholte Prozesse); T08 Szenario-Harness für zusammenhängende CPU-Schritte mit Hash/Korrektheit und später ganze Match-Workloads. Kein BenchmarkDotNet ausgeführt; keine so rigorose JIT-/Ausreißer-/Overheadkontrolle.

Quellen (19.12.2026):
- https://learn.microsoft.com/dotnet/core/testing/test-platforms-overview (Unit-Test-Framework und Runner trennen; VSTest/MTP)
- https://learn.microsoft.com/dotnet/core/tools/dotnet-test (.NET 10 Runner-Konfiguration)
- https://benchmarkdotnet.org/articles/guides/how-it-works.html (isolierte Builds, Pilot/Warmup/Actual, Overheadmessung)

## Messmethodik
3 neue .NET Release-Prozesse; 18 Szenarien je Prozess (1k,10k,50k × 6 Varianten: uniform overview scan/chunks/aggregate, near scan/chunks, crowded near chunks). Seed 42, 900×660, near center (1500,1500), zoom=2, Alpha=0,5. Uniform bedeutet verteilt auf 16 Sektoren, crowded alle Agenten in Sektor 5. Pro Fall 90 Warmup, 300 Samples, ein synthetischer Tick pro Sample, dann eine Renderplanung. Step+Publish+Index unabhängig von View; Plan separat (keine GPU/API-Calls). CSV enthält jeden Sample, JSON die Perzentile (nearest rank) pro Fall; Darstellung im T07-Bericht als Median der drei jeweiligen p50/p95, nicht als zusammengelegte Perzentile. Messschleife ohne Logging; Allocations via GC.GetAllocatedBytesForCurrentThread nur während Schritt+Plan gemessen, Hash/Unabhängigkeitsprüfung/Datei-/Statistikausgabe außerhalb. WorkingSet und ManagedBytes Momentaufnahme nach Fall, enthalten Prozess/Runtimedaten und andere Arrays, nicht exakter Speicher je Subsystem. Alle drei Läufe pro Fall gleiches final hash (und Vergleich mit World ohne Renderplanung); keine allokierten managed Bytes im gemessenen Loop (0 je 300 Samples). 16.200 Rohsamples (3 × 18 × 300); Variabilität, JIT/TieredCompilation, Reihenfolge, GC, geteilter Host bleiben Einflussfaktoren, insbesondere 1k vs. 10k. Keine Hardwaregrenzen aus Einzelmessung ableiten.

- [Run 1](../../../experiments/results/T08-bench-1.json) · [Samples 1](../../../experiments/results/T08-samples-1.csv)
- [Run 2](../../../experiments/results/T08-bench-2.json) · [Samples 2](../../../experiments/results/T08-samples-2.csv)
- [Run 3](../../../experiments/results/T08-bench-3.json) · [Samples 3](../../../experiments/results/T08-samples-3.csv)

## Prozessregression

[Release-Bericht JSON](../../../experiments/results/T08-release-report.json), [JUnit XML](../../../experiments/results/T08-release-report.xml), [Konsolenlog](../../../experiments/results/T08-release-run.txt), [Selftest](../../../experiments/results/T08-runner-selftest.txt). 42 Schritte (inkl. gekapseltem Selftest, 20 Restore-/Build-Schritten, Imports, Probe-/Replayläufe). T01 Runtimehash, T02 vier Backend-Hashes und Mod-Matrix, T03 600 Ticks und unabhängiges Replay, T04 Navigation, T05 Rules/Code-Mod/Roundtrip/Extraktion, T06 Netzwerk/Replay/Desync, T07 Model/Godot. Mod-DLL lokal neu gebaut, Hash des T05-Replay deshalb je Checkout potenziell abweichend: neue T05-Fixtures werden selbst verifiziert; keine automatische Code-Mod-Aktivierung. Godot-Header/Imports/Marker und bei finaler Runner-Version keine ERROR:/SCRIPT ERROR:-Zeilen; keine GPU. Runner gibt bei Fehler nonzero und bei optional ausgelassenem Godot explizit Skip aus; fehlende Godot-Exe in einem Muss-Job muss extern ein Gate sein. Separate Logs in artifacts, nur ausgewählte Report-/Rohdaten versioniert.

Anleitung [experiments/README.md](../../../experiments/README.md), [CI-Plan](../CI_PLAN.md), ADR [0008](../../adr/0008-test-and-benchmark-harness.md). CI/Windows/FPS/Produkt-Unit-Tests offen.

Debug: [JSON](../../../experiments/results/T08-debug-report.json), [JUnit](../../../experiments/results/T08-debug-report.xml), [Log](../../../experiments/results/T08-debug-run.txt) – ebenfalls 42/0/0. Berichte der Vorprüfung wurden teils vor dem abschließenden Versionsbump erstellt; die JSON-Version gibt jeweils die damals gelesene VERSION an.

**Clean-ZIP-Nachprüfung:** Vollständiger Release-Suite-Lauf aus frisch entpacktem v0.0.4 nach Locked Restore/Build des Harness (0 Warnungen/0 Fehler) erneut 42/0/0. Release-Report enthält diesen finalen Lauf; Debug-Report bleibt aus der Vorprüfung. Mit `--suite render` ohne Godot: 2 passed / 0 failed / 1 skipped wie beabsichtigt, [Skip-Log](../../../experiments/results/T08-optional-skip.txt). [Nachprüflog](../../../experiments/results/PHASE-0034-clean-checkout.txt). Finale Quellen/Projekt-/Lockdateien byteidentisch zum geprüften ZIP-Checkout.
