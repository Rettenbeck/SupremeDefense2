# Lizenzkonzept für SD2 – Apache-2.0 für Code

19.12.2026 · REQ-PROJ-004/006 · Nutzer hat nach v0.0.5 Apache-2.0 für Programmcode bestätigt. **Ab v0.0.6: [LICENSE](../../../LICENSE) und [Lizenzumfang](../../../LICENSE-SCOPE.md), keine öffentliche Veröffentlichung beauftragt.** Drittanbieterbedingungen gelten unverändert. Technische Orientierung anhand veröffentlichter Lizenztexte, keine Rechtsberatung.

| Lizenz | Konzept | Kommerzielle Verwendung | Bei Weitergabe geänderter Fassungen | Für SD2 |
|---|---|---|---|---|
| MIT | permissiv | ja | Lizenz- und Copyright-Hinweis beibehalten; keine Pflicht zur Veröffentlichung eigener Änderungen | geringste Reibung für Mods, Integrationen, Forks; keine ausdrückliche Patentlizenz wie Apache |
| Apache-2.0 | permissiv | ja | Lizenz, einschlägige Notices, Änderungen kennzeichnen; keine generelle Quellcodepflicht | ausdrückliche Patentlizenz und Patent-Terminierung, klare Beitragsregeln; mehr Formalitäten |
| MPL-2.0 | file-level Copyleft | ja | bei Verbreitung geänderter MPL-Dateien deren Quelltext unter MPL verfügbar machen; separate Dateien können andere Lizenzen tragen | Kompromiss für gemeinsame Engine-Verbesserungen bei separaten Mods und Integrationen |
| GPL-3.0-only | starkes Copyleft | ja | Verbreitung eines abgeleiteten Gesamtwerks grundsätzlich unter GPL samt korrespondierendem Quellcode; genaue Abgrenzung beachten | sinnvoll wenn Offenheit von Forks zentral; kombinierte/proprietäre Plugins/Steam-SDK/DRM im Einzelfall prüfen |

Alle vier sind OSI-anerkannte Open-Source-Lizenzen. Kommerzielle Nutzung ist möglich; Open Source bedeutet nicht kostenloser Vertrieb. Eine echte Open-Source-Lizenz gestattet auch Dritten kommerzielle Nutzung im Rahmen ihrer Bedingungen. Private Modifikationen begründen bei diesen Lizenzen nicht automatisch Pflicht zur Weitergabe. Konkrete Urheber-/Patentrechte und Kompatibilität, insbesondere bei Steamworks SDK und Drittbeiträgen, vor öffentlichem Release prüfen.

**Historischer Vorschlag, jetzt Nutzerentscheidung: Apache-2.0 für Code**, wenn eine offene, leicht integrierbare Plattform mit proprietären oder offenen Mods, Steam-Option und kommerziellen Forks gewünscht ist; MIT für größtmögliche Einfachheit. Wenn Nutzer verhindern möchte, dass verteilte Verbesserungen der Engine-Dateien geschlossen bleiben, MPL-2.0 als Alternative. GPL nur bei explizit gewolltem starkem Copyleft und geklärter Integrationsstrategie. Kein automatisches Mitlizenzieren von Nutzer-Assets, Legacy-Code oder Drittanbieterkomponenten.

## Separate Kategorien
- Eigener Engine-/Spielcode Apache-2.0; Lizenz separater Rules/Beispielmaps und Dokumentation noch offen. Daten und nicht-triviale Programm-/Skriptlogik differenzieren.
- Artwork, Sounds, Musik, Schriftarten und Marken: separate Herkunfts-/Lizenznachweise. Eigene Assets ggf. CC BY 4.0 oder CC0 nach expliziter Freigabe, nicht pauschal Drittbilder. Projektbezeichnung/Markenrechte werden durch eine Softwarelizenz nicht automatisch gewährt. T07 verwendet erzeugte geometrische Platzhalter.
- Mods: Autoren wählen Lizenz eigener Inhalte nur im rechtlich zulässigen Rahmen; Mod-API-Vertrag/Mod-Distribution separat. Code-Mods nicht aus untrusted Quelle ausführen. 
- Beiträge: Contribution Guidelines und Rechte-/Provenienzprüfung vor öffentlichem Repo. Keine stillschweigende Einbindung von Code/Assets aus Supreme Defense (Altprojekt).
- Godot MIT und Drittanbieterhinweise aus Upstream-COPYRIGHT; .NET Runtime MIT und Drittanbieter-Notices. Beide Lizenzhinweise im Binary-Paket, vollständige SDK/Editor werden nicht mit ausgeliefert. NuGet-Quellrepo-Inventar ist nicht automatisch Binary-SBOM. [NuGet-Inventar](../../../experiments/results/T09-dependency-audit.json) enthält exakt gelockte Paketversionen, NuGet contentHash plus SHA-512 der wiederhergestellten nupkg und Publisher-Metadaten. Plattform-/Build-Plugins, native Libraries, Runtime-Packs, Godot-SDK und Toolchain separat prüfen.

## Quellen
- MIT: https://opensource.org/license/mit
- Apache-2.0: https://www.apache.org/licenses/LICENSE-2.0 und https://opensource.org/license/Apache-2.0
- MPL FAQ und Lizenz: https://www.mozilla.org/en-US/MPL/2.0/FAQ/ und https://www.mozilla.org/MPL/2.0/
- GPLv3: https://www.gnu.org/licenses/gpl-3.0.html und https://opensource.org/license/gpl-3.0
- Godot: https://godotengine.org/license/
- Microsoft .NET Runtime: https://github.com/dotnet/runtime/blob/main/LICENSE.TXT (im tatsächlichen Runtime-Paket mitgelieferte Version der Texte maßgeblich)
- CC BY und CC0 (nur Kandidaten für eigene Assets): https://creativecommons.org/licenses/by/4.0/ und https://creativecommons.org/publicdomain/zero/1.0/

## Befund T09

16 gelockte NuGet-Pakete im gesamten Experimentrepo, nicht notwendigerweise im Export. Arch/Arch.LowLevel/ZeroAllocJobScheduler: Apache-2.0; GodotSharp(-Editor), Godot.SourceGenerators, CommunityToolkit.HighPerformance, Microsoft.Extensions.ObjectPool, Flecs.NET-Pakete, Friflo.Engine.ECS: MIT gemäß Paketmetadaten. Collections.Pooled enthält LICENSE.txt (MIT). Drei transitive Friflo.Json-Pakete deklarieren LGPL-3.0-only; nur vergleichende Probe T02, keine geplante Produktionsabhängigkeit. Rendering Lab exportiert nur sein Model und Godot/.NET, nicht ECS-Vergleichsprobes. Source-ZIP enthält Referenzen/Lockfiles, nicht heruntergeladene NuGet-Archive. Upstream-Herkunft und Pflichten verteilter Binärdateien vor öffentlichem Release separat vollständig prüfen.

**01.1:** T09-Inventar erweitert auf src/tests; [33 Pakete](../../../experiments/results/PHASE-011/dependency-audit.json), 17 zusätzliche Testabhängigkeiten xUnit/Microsoft MIT/Apache-2.0 laut NuGet-Metadaten. Nicht mitgeliefert im Headless-Binary; keine vollständige Compliance-Freigabe.

**01.2:** Arch 3.2.0 + fünf transitive NuGet-Pakete erstmals Bestandteil produktiven Headless-Payloads. Unveränderte Paket-/deklarierte Upstream-Commit-Lizenz-/Noticetexte und ORIGIN.json mit Paket-SHA-512 unter [third_party/ecs](../../../third_party/ecs/README.md), Release kopiert und prüft diese; kein Test-/Godot-Assembly in Payload. Kein öffentlicher Release oder vollständige Rechts-/Security-Freigabe.
