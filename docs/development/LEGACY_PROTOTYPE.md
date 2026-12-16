# Historische Referenz: Supreme Defense (C++)

Der Nutzer hat im früheren Gespräch einen frühen C++-/SFML-Prototyp als Archiv SupremeDefense.zip beigefügt, nicht das vollständige Repo (SFML fehlt). Es ist kein Teil dieser Auslieferung. Die folgenden Erkenntnisse stammen aus der im bisherigen Dialog sichtbaren statischen Sichtung ausgewählter Dateien. Dieses Release hat das ZIP nicht erneut gelesen, nicht gebaut und keinen vollständigen Audit durchgeführt. Kein direkter Port geplant; Domänenideen übernehmen, technische Entscheidungen neu evaluieren.

| Bekannte Stelle | Beobachtung aus früherer Sichtung | Relevanz |
|---|---|---|
| include/ECS/entity_manager.hpp, component_registry.hpp, entity.hpp | Existieren mit vielen Komponenten (Health, Ownership, Team, Weapon, Projectile, Position, Movement, etc.) | ECS/Registrierung, Parent-Child-Domänenidee |
| src/Game/game_logic.cpp | Explizite Update-Reihenfolge: collision cleanup, Worlds/Maps, enemies, collisions, weapons, projectiles, techs, actions, player list, replay enqueue; update(float deltaTime) | Reihenfolge gut, variabler float-Schritt nicht neuer Standard |
| src/Game/game_serial.cpp | Asset Manager, Entity Manager, Collision Tracker, Replay als JSON; dump(4) | Kompatible Snapshot-Idee |
| src/Game/game_movement.cpp | Grid-Pfad mit Zwischenzielen und float-Weltbewegung; Pfadfindung für Radius; passPositionToChildren | Grid + kontinuierliche Bewegung, Transformbindung; neue deterministische Zahlen |
| src/Game/game_actions.cpp, include/Action/action_queue.hpp | Zentrale ActionQueue, command/entity/player/data, Replay bei frameCount; einige asserts/Requirements-Aufrufe | Commands, tickweise Log-Aufzeichnung; neue vollständige Validierung/Atomizität nötig |
| include/App/Layers/network_layer.hpp | SocketBackend-Abstraktion, SFML, Status, Discovery, Action-Weitergabe; kein Nachweis vollständiger Synchronisation | Session/Transportschnittstelle und LAN Discovery |
| include/ECS/tech_components/ | Tech, ActiveTech, GiftTech | Übertragbare/flexible Technologie |
| src/Renderer/... | Basic Renderer, getrennte Draw/GUI/Interaction | Render-Trennung |
| include/App/Layers/, Services/ | App-Layer, Timer, Logger, Services | Referenz, kein zwingendes neues Pattern |

Frühere Worlds/Maps-Hierarchie diente auch separaten Spieler-Maps. Überholt durch Nutzerpräferenz einer gemeinsamen flachen Karte mit abgegrenzten Bereichen. Alte Assetmanager-Erzeugung aus C++ sicherte Standard-Rules; bevorzugter neuer Weg eingebettete JSON-Ressourcen plus Registry. Codebeobachtungen sind keine Belege für erfolgreiches Netzwerkspiel oder Determinismus. Bei späterem Bedarf Originalarchiv gezielt neu einlesen.
