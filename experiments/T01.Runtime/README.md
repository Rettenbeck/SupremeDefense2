# T01: Runtime / Core / Godot

Siehe gemeinsame [Experimentanleitung](../README.md) und [T01-Auswertung](../../docs/development/evaluation/T01_RUNTIME_AND_GODOT.md). ProbeCore ist net10.0 ohne Godot-Referenz, mit Arch als getesteter Abhängigkeit. ProbeCli und ProbeGodot binden dieselbe Assembly. Der einfache Integer-Test und die zusätzliche Arch-Query ergeben denselben SHA-256. Die JSON-Rules sind als Ressource eingebettet. Alle Klassen sind wegwerfbare Experimenttypen und kein Produktivcode. Der Godot-Client beendet sich bei `-- --smoke` ohne UI, sonst zeigt er ein Label.
