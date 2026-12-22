# Arbeitsanweisungen für Supreme Defense 2

Dieses Repository ist das langfristige Projektgedächtnis von SD2. Der Chat dient Diskussion und Arbeitskoordination. Lies vor jeder neuen Iteration zuerst `PROJECT_CONTEXT.md`, `docs/specification/README.md` und die relevante Spezifikation, `docs/REQUIREMENTS.md`, `docs/ROADMAP.md`, `docs/DECISION_LOG.md`, `docs/OPEN_QUESTIONS.md` und die jeweils betroffenen Fachdateien. Beachte ggf. neuere explizite Entscheidungen des Projektinhabers; halte sie im Repository nach.

## GitHub-Workflow (vom Projektinhaber freigegeben)

- Das zentrale öffentliche Repository ist https://github.com/Rettenbeck/SupremeDefense2, Branch `main`. Der Projektinhaber hat direkte Veröffentlichungen auf `main` für die vereinbarten Entwicklungsiterationen ausdrücklich erlaubt. Keine Pull Requests erforderlich, solange nichts anderes vereinbart ist.
- Vor jeder Iteration Remote-Stand und lokale Basis vergleichen; neue Nutzer-Commits, fremde Dateien und Konflikte berücksichtigen. Keine Force-Pushes, Löschungen fremder Dateien oder Umschreibung der bestehenden Remote-Historie ohne gesonderte Freigabe.
- Nach Implementierung, Tests und Dokumentation lokale Commits und Versionstag erzeugen, die geprüften Projektdateien auf GitHub veröffentlichen, Remote-Head und Blob-Hashes vergleichen und die ausführbare Windows-Version weiter bereitstellen. ZIP-Archive bleiben zusätzlich verfügbar.
- Wenn natives authentifiziertes Git nicht verfügbar ist, die autorisierte GitHub-Verbindung benutzen (Trees/Commits, erwarteter Head, Fast-Forward, Hashprüfung). Dann sind Remote-Commit-IDs möglicherweise nicht identisch mit lokalen Commit-IDs; lokale Original-IDs im Remote-Commit dokumentieren. Keine Remote-Tags behaupten, sofern sie nicht tatsächlich erstellt und geprüft wurden. Native Git-Tags/Push bevorzugen, sobald verfügbar.
- Nutzer-PC: GitHub-Clone separat halten und per `git pull --ff-only origin main` aktualisieren; ZIP-Builds in getrennte Verzeichnisse entpacken.

## Zusammenarbeit

- Der Projektinhaber bestimmt Vision, Prioritäten und Gameplay, testet Releases praktisch und gibt größere Richtungsentscheidungen frei. Die KI übernimmt Konzeption, Implementierung, automatisierte Tests, Dokumentation und Packaging.
- Vor einer Iteration Ziele, Umfang, Nichtziele und Akzeptanzkriterien festlegen. Bei unklaren richtungsweisenden Entscheidungen nachfragen; reversible Details begründet vorschlagen und ausweisen.
- Nur tatsächlich überprüfte Ergebnisse als implementiert oder erfolgreich getestet markieren. Keine Plattformkompatibilität, Performance, Builds oder Funktionsfähigkeit ohne Beleg garantieren.
- Status von Anforderungen unterscheiden: ABGESTIMMT, VORSCHLAG, ZIEL, EXPERIMENT, OFFEN. Implementierungsstand separat führen. Anforderungen nicht stillschweigend entfernen; Änderungen mit ID, Begründung und ggf. ADR dokumentieren.
- Konzeptionell bestätigte Features sind keine Verpflichtung, alles im ersten Meilenstein umzusetzen. Mechanismen für konkrete Anwendungsfälle entwickeln; keine universelle Engine auf Vorrat.
- Dokumentation auf Deutsch, technische Bezeichner, Dateinamen und Quellcode bevorzugt Englisch. Apache-2.0 für eigenen Programmcode ist vom Nutzer bestätigt (LICENSE-SCOPE.md); keine weitere Lizenz oder Veröffentlichung eigenmächtig festlegen.
- Vollständige versionierte Repository-Auslieferung (ZIP, möglichst später zusätzlich startbare Windows-Version), nicht nur Diffs. Keine privaten Daten, Secrets, generierte unnötige Buildartefakte oder Fremdassets ohne geklärte Rechte. Git-Historie und Release-Tag nachvollziehbar halten.
- Vor Abgabe Dokumentation/Build/Teststand prüfen, Changelog, Roadmap, Kontextdatei, offene Fragen und bekannte Einschränkungen aktualisieren. Archivinhalt verifizieren. Nächsten Schritt klar benennen.

## Architekturleitplanken

- Simulation strikt frontendunabhängig, headless-fähig, deterministisch; feste Ticks, explizite Reihenfolge, kontrollierter RNG, kanonischer Hash. Kein direkter ECS-Schreibzugriff von UI, Netzwerk oder Ingame-Automatisierung.
- ECS-Komposition statt tiefer Klassenhierarchien. Parent beschreibt strukturelle Zugehörigkeit, Ownership und Team separat. Stabile Entity-IDs und typisierte Referenzen.
- Definitionsdaten (Rules) und veränderlicher State trennen. Standard-Rules im Build enthalten; externe Rules, geordnete Patches, Validierung und Export berücksichtigen.
- Controller/Teilnehmer vom Ingame-Spieler trennen; dieselben Commands offline, online und im Replay; Gameplay-Permissions unabhängig von Netzwerkberechtigung.
- Render- und Audioeffekte sind kosmetisch; niemals Simulationslogik aus Framerate, GPU-Physik oder Wandzeit ableiten.
- Tags, Capabilities, Anforderungen und Presentation-Metadaten bewusst unterscheiden. Kompatibilität, UI-Stabilität und Werteherkunft nachvollziehbar machen.
- Gameplay-Design: PvE-Tower-Defense zuerst, kein RTS-Micromanagement, keine Gegner-Gegner-Kollisionsauflösung, kein Fog of War. Tower War, mobile Verteidigung und Modding später.
- Performanceziele sind Benchmarkhypothesen, keine harten Obergrenzen. Erst messen, dann optimieren.

## Bei einer neuen Sitzung

1. Version/Commit und aktuellen Meilenstein feststellen.
2. Anforderungen und Entscheidungshistorie einlesen.
3. Neue Nutzerwünsche mit Bestand abgleichen; Konflikte und offene Fragen explizit machen.
4. Nur die nächste vereinbarte Iteration bearbeiten, nicht die gesamte Roadmap.
5. Tests/Validierung samt Umgebungsgrenzen dokumentieren; vollständigen Stand ausliefern.
