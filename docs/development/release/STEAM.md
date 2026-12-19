# Steam-Vorbereitung – optionale Integration

19.12.2026 · REQ-PROJ-006, REQ-NET-001–006, REQ-MOD-001–004. Kein Steam-Konto angelegt, keine Gebühr gezahlt, kein AppID, kein SDK hinzugefügt oder Spiel veröffentlicht. Nicht erforderlich für die erste spielbare Version.

## Technische Trennung (Vorschlag)
- SD2.Core / Simulation bleibt .NET, ohne Godot-/Steam-Referenz.
- Session/Netzwerkprotokoll selbst definiert; Transport-Abstraktion für LAN/Direktverbindung bzw. optional später Steam Networking Messages/Sockets und Relay. Nicht aus Steam-P2P-Identität automatisch Spielberechtigungen herleiten; denselben Command-/Hash-/Modset-Check anwenden. Steam Hosted Dedicated Server/Relay Voraussetzungen später klären.
- Optionale SD2.Platform.Steam-Integration hinter Schnittstellen für Lobby/Einladungen, Identität/Authentifizierung, Transport, Workshop/UGC, Achievements, Cloud. Offline/Standalone-Adapter ohne Steamworks-SDK, Steam-unabhängige LAN und lokale Rules/Mods/Saves. Kein DRM-Zwang; SteamAPI.Init-Ausfall explizit behandeln, nicht Session/Simulation unbrauchbar machen.
- Workshop ist ein Distribution-/Versionskanal, kein Trust-Signal: identische Sim-Mods per Hash prüfen, neu heruntergeladene DLLs nicht automatisch ausführen. Save/Replay bleibt menschenlesbar lokal und kann ohne Steam geteilt werden. Steam Cloud optional mit Größen-/Konfliktlimits.
- Build/Depot: zunächst Windows x64, Ordner mit EXE, PCK und data_* / .NET-Laufzeit. Ein Depot für Windows, später weitere Depots nur bei Bedarf. SteamPipe ContentRoot ist derselbe geprüfte Payload (nicht Source ZIP oder Editor/SDK). Entwicklungs-/Beta-Branches, Depot-Mount- und Launch-Option für den EXE-Pfad. Keine echten AppID/DepotID oder Anmeldeinformationen in Repo; VDF erst mit zugewiesenen IDs und SDK/Vertrag.
- Native Steamworks-DLL bzw. C# Wrapper später separat evaluieren (SDK-Vertragsbedingungen, Wrapper-Lizenz, Version, Security, SDK-Redistribution). Kein behauptetes Freigabeverhältnis zwischen beliebigen Open-Source-Lizenzen und Steam SDK/DRM.

## Veröffentlichung organisatorisch (noch kein Auftrag)
Valve dokumentiert Steam Direct: Partner-Onboarding, Identitäts-/Steuer-/Bankangaben, App-Gebühr normalerweise 100 USD bzw. Äquivalent pro Produkt; laut Valve unter Bedingungen ab 1.000 USD adjusted gross revenue recoupable, nicht rückerstattbar. Fristen im offiziellen Steam-Direct-Portal vor Release prüfen (Wartefrist nach App-Gebühr, sichtbare Coming-Soon-Seite, Store-/Build-Review); keine zeitkritische Anmeldung jetzt nötig. Steam-Release ist erst nach spielbarem Produkt, Nutzerfreigabe, Rechteklärung, realem Windows-Build-Test, Store-/Preis-/Vertriebskonzept und Vertragsprüfung sinnvoll. Kein kostenloser Zwang durch Open Source, aber Drittanbieter-Nutzung nach gewählter Lizenz.

## Offizielle Quellen (Stand 19.12.2026)
- https://partner.steamgames.com/steamdirect/
- https://partner.steamgames.com/doc/gettingstarted/appfee
- https://partner.steamgames.com/doc/sdk/uploading (SteamPipe)
- https://partner.steamgames.com/doc/features/multiplayer/networking
- https://partner.steamgames.com/doc/features/multiplayer/matchmaking
- https://partner.steamgames.com/doc/features/workshop
- https://partner.steamgames.com/doc/features/cloud
- https://partner.steamgames.com/doc/features/drm

Kein Steam-spezifischer Teil im T09-Prototyp; nur Steam-kompatibler Distributionsgrundgedanke, keine bestätigte Steam-Abnahme.
