# CI-Konzept (Phase 00.3.4, Vorschlag)

Keine Remote/CI-Veröffentlichung eingerichtet. Lokaler .NET-Harness als Grundlage für eine spätere Plattformwahl (GitHub Actions, GitLab CI, eigene Runner). Kein Anbieterzwang, keine Secrets oder privaten Artefakte einchecken.

## Pipeline-Stufen
1. Auf sauberem Checkout .NET SDK laut global.json und Godot .NET laut ADR 0001 installieren, SDK-/Assetchecksummen gegen offizielle Quelle prüfen; Cache keyed nach OS, SDK, Lockfiles. Locked restore + Build. Warnungen zunächst erfassen, Fail bei Build-Fehler.
2. Build Harness in Debug und Release; pro Konfiguration `dotnet <Harness.dll> --suite all --config <Konfiguration> --out <eigenes Verzeichnis>`. Linux x64 und Windows x64 (Windows noch zu verifizieren). Godot-Exe explizit mit `--godot` für Runtime-/Rendering-Headless-Tests. Diese laufen immer gegen Godot Debug; separate unveröffentlichte GUI-/Export-Gates.
3. JUnit-XML und JSON plus Einzelprotokolle/Replay-Fixtures hochladen (keine vertraulichen Benutzerdaten). Exit != 0 blockiert Merge/Release; fehlendes optionales Godot = Skip, **für Release-Gate muss dessen Test tatsächlich bestanden sein**. Muss bei geplantem CI-Job Fehler sein, falls Godot fehlt. Keine grüne Aussage über nicht ausgeführte Tests.
4. CPU-Benchmarks in separatem Release-Job, möglichst exklusiver, identischer Runner, mehrfach frische Prozesse, warmup + Rohsamples, Median/P95/P99, allokationen; JSON und CSV archivieren. Keine absolute Laufzeit als Build-Fail auf geteilten Rechnern. Nach Nutzerhardware-Baseline reell relevante Regression-Schwelle und Vergleichshardware definieren.
5. Windows x64 reales Starten, GUI-/GPU-Prüfung mit bekannten Szenarien und Kamera/Selection-Sichttest; später signier-/exportier-/package-fähiger Build über separaten Job. Artefakt aus sauberem Checkout erneut testen, Manifest mit Version/Commit/Build-/Engine-Mod-Identität.
6. Später bei Produktcode Unit-Tests mit gewähltem Framework plus Integration/Replay/Property tests; T01–08 Probes als technische Regression/Referenz behalten, nicht blind mit Produkt-API verbinden.

## Status heute
T08 Harness liefert strukturierte Prozessreports, Exit-Code, Timeouts, erwartete Marker und Hashes, explizite Skip-Status und lokale Logs. Es ist kein general-purpose Unit-Test-Framework und keine BenchmarkDotNet-Alternative für alle Microbenchmarks. Echter CI-Runner, Windows-Ausführung, GPU-Capture/Export, Signaturen, Coverage und Release-Publikation ausstehend.

Update T09: Release-Tool und gepinnte Presets vorhanden ([Build-Anleitung](release/BUILD_AND_DISTRIBUTION.md)); Windows-Cross-Export und Linux-Release-Smoke ausgeführt. Als CI-Schritt nach Regression: sauberer Checkout, locked RID restore, Release-Presets, ZIP-Verify, Artefakte pro Target, Headless-Run auf passender Plattform, manueller Windows-GUI-Gate, optional signierte Veröffentlichung erst nach Lizenzentscheidung. CI nicht eingerichtet.

Stand 00.4: v0.0.5 Windows-Start vom Nutzer bestätigt. Production-Solution und Tests ab 01.1, xUnit Kandidat; [Engineering](../specification/06_ENGINEERING.md). Kein realer CI-Runner eingerichtet.

**01.1:** Root-Solution/locked restore/Debug+Release und native xUnit XML-Reports vorhanden, erste produktive Testmatrix. MTP dotnet test in Sandbox IPC-blockiert, alternative native Runner verifiziert; Windows/CI weiterhin offen.
