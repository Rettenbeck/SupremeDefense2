# ADR 0008 – Prozessregression und Szenario-Benchmarks
- Datum: 19.12.2026
- Status: **vorgeschlagen**; T08 Harness ausgeführt.
- Anforderungen: REQ-TEST-001–002, REQ-SIM-006, REQ-PERF-002.

## Entscheidungsvorschlag
Cross-platform C#-Harness für unabhängige CLI/Mod/Godot/Netzwerkprozesse mit Locked Restore, explizitem Exit-Code+Hash/Marker, Timeout, einzelnen Logs, JSON/JUnit XML, Skip-Wahrheit. Release-CPU-Szenarien getrennt von funktionalen Assertions, mehrfache Prozesse, Rohsamples und Kontext. Keine Timing-Assertion ohne Referenzhardware. Später Unit-Tests mit gewähltem Framework (xUnit Kandidat, NUnit/MSTest Alternativen), BenchmarkDotNet für isolierte Microbenchmarks Kandidat, keine unbelegten Runtime-Build-Vergleiche.

## Evidenz
[T08](../development/evaluation/T08_TEST_BENCHMARKS.md): 42 Schritte über T01–T07 bestanden, Failure/MissingMarker/Timeout zuverlässig abgelehnt, 3×18×300 CPU-Samples mit identischen Statehashes. Headless-Godot explizit, kein GPU-Nachweis. [CI-Plan](../development/CI_PLAN.md) noch nicht extern eingerichtet.

## Konsequenzen
Keine neue Testabhängigkeit, alte CLI-Spikes bleiben unverändert; Testframework und CI-Anbieter später bewusst wählen. Zeitlimit und Debug/Release getrennt, Goldenhash bewusst nur bei Semantikänderung aktualisieren. Windows/GUI/Export-Tests, echte Coverage, Framework- und CI-Entscheidung noch offen. Reproduzierbarer Benchmark nicht automatisch reproduzierbare Performance.
