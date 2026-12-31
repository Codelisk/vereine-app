# vereine-app

App von Vereineapp für Android und iOS. Sie entlastet das Ehrenamt in Vereinen, zuerst für Fußballvereine. Gebaut mit .NET MAUI Blazor Hybrid auf [Shiny](https://shinylib.net), veröffentlicht mit NativeAOT.

Weitere Teile: `vereine-api` (Backend, .NET 11 und Microsoft Orleans) und `vereine-web` (Verwaltungswebseite, Astro).

## Stack

| Bereich | Wahl |
|---|---|
| Laufzeit | .NET 11 (neueste Vorschau, siehe `global.json`), C# `preview` |
| App | .NET MAUI 11, Blazor Hybrid (`BlazorWebView`) |
| Basis | Shiny Hosting, Shiny Mediator (MAUI und Blazor), Shiny Configuration |
| Veröffentlichung | NativeAOT, volles Trimmen (`docs/adr/0002-nativeaot.md`) |
| Plattformen | Android (ab 8.0, API 26), iOS (ab 15) |
| Design | Designsystem aus vereine-web (`design/`), nach dem Vorbild von Spotify (Encore), Icons von Phosphor (MIT) |

## Voraussetzungen

- .NET-SDK aus `global.json` mit Workload `maui-android` (und `maui-ios` auf macOS). Auf dem Vereineapp-Server: `source /srv/business/vereineapp/dev/env.sh`.
- Android-SDK (`ANDROID_HOME`) und JDK 17.
- iOS nur auf macOS mit passendem Xcode.

## Kommandos

```bash
dotnet tool restore                                               # lokale Werkzeuge (maui CLI mit DevFlow)
dotnet build src/Vereine.App -f net11.0-android                   # Debug-Build
dotnet build src/Vereine.App -f net11.0-android -t:Run            # auf Emulator oder Gerät starten
dotnet publish src/Vereine.App -f net11.0-android -c Release      # NativeAOT, AAB und APK unter artifacts/publish
dotnet publish src/Vereine.App -f net11.0-ios -c Release -r ios-arm64   # macOS
```

Build-Ausgaben liegen unter `artifacts/` (`UseArtifactsOutput`). Warnungen sind Fehler.

Jeder Build ruft `tools/check-design.sh` auf: feste Farben, Schriftgrößen, Abstände, Inline-Styles oder unbekannte
Tokens brechen ihn ab. Das Designsystem selbst wird in vereine-web gepflegt (`npm run design` dort schreibt die
erzeugten Dateien hierher, `docs/adr/0003-designsystem-aus-vereine-web.md`).

## Aufbau

```
src/Vereine.App/
  MauiProgram.cs            Shiny, Mediator, BlazorWebView, Konfiguration, DevFlow (nur Debug)
  App.xaml(.cs)             App-Rahmen, öffnet MainPage
  MainPage.xaml(.cs)        Seite mit der BlazorWebView
  Components/               Router, Layout, Seiten (Razor); Design/ mit Icon-Komponente
  Infrastructure/           Querschnitt, z. B. Kopfzeilen für HTTP-Aufrufe
  Platforms/Android|iOS/    Plattformeinstieg, Manifest, Info.plist, Privacy-Manifest
  Resources/                App-Icon und Splash; Styles/ mit erzeugten Farben für XAML und MSBuild
  wwwroot/                  index.html, icons.svg, css/ (tokens.css und base.css erzeugt, app.css App-Eigenes)
  appsettings*.json         Konfiguration (gemeinsam plus Android bzw. Apple)
tests/Vereine.App.Tests/    Start der WebView ohne Gerät
docs/adr/                   Architekturentscheidungen
tools/                      Hilfsskripte (Shiny-Skills aktualisieren, check-design.sh)
```

## API-Anbindung

Die App spricht vereine-api über Shiny Mediator HTTP. Die Contracts stehen von Hand in `src/Vereine.App/Api/`, mit `[Post]`, `[Get]`, `[Delete]` und `[Body]`; der Mediator-Generator erzeugt daraus die Handler. Maßgeblich ist die OpenAPI-Beschreibung der API (`/openapi/v1.json`, eingecheckt in vereine-web).

- Warum nicht `<MediatorHttp>` aus der OpenAPI-Datei: Dessen JSON-Konverter lesen den Body über Reflection und fallen mit `IL2026`/`IL3050` durch. Ohne Konverter sieht der JSON-Generator die generierten Typen nicht (`SYSLIB1030`).
- Neuer Endpunkt: Contract anlegen, Body und Antwort in `ApiJsonContext` eintragen. Ohne Eintrag wirft der Aufruf zur Laufzeit `No JsonTypeInfo registered`.
- Registrierung in `MauiProgram`: `.AddStrongTypedHttpClient()` im `AddShinyMediator`-Aufruf.
- Basis-URL je Namespace unter `Mediator:Http` in `appsettings.json`. Für die Entwicklung: `http://localhost:5610`, im Android-Emulator `http://10.0.2.2:5610`. Klartext-HTTP erlaubt nur der Debug-Build (`MainApplication`).
- Jeder Aufruf bekommt Kopfzeilen aus `Infrastructure/AppHttpRequestDecorator` (App-Version, Gerät, Sprache, Zeitzone, Token der Sitzung).
- Bei einer Ablehnung gibt der Handler nur den Statuscode als `HttpRequestException` weiter, nicht die Meldung der API. Die Texte stehen deshalb in `Infrastructure/LoginFlow`.

## Anmeldung

Ablauf wie im ADR 0003 von vereine-api: E-Mail, Code, bei neuen Adressen der Name. Seiten unter `Components/Pages/Login`, Zustand zwischen den Schritten in `Infrastructure/LoginFlow`. Das Token liegt in `Infrastructure/SessionStore` im sicheren Speicher von Shiny (`StoreKeys.Secure`). `MainLayout` schickt ohne Sitzung zum Einstieg, `EntryLayout` mit Sitzung zur Startseite. In der Entwicklung steht der Code im Log der API.

Pfeil und Zurück-Taste von Android gehen denselben Weg durch den Verlauf der WebView (`Infrastructure/BrowserHistory`, `MainPage.OnBackButtonPressed`). Auf `/` und `/einstieg` verlässt die Taste die App.

Sind mehrere Geräte verbunden, gezielt deployen: `-t:Run -p:AdbTarget="-s emulator-5620"`. Im Debug-Build liegen die Assemblies per Fast Deployment auf dem Gerät, ein `adb install` der APK allein startet deshalb nicht.

## Agenten und Werkzeuge

Alles projektlokal und eingecheckt:

- `.claude/skills/`: Shiny-Skills (unverändert aus [shinyorg/skills](https://github.com/shinyorg/skills), aktualisieren mit `tools/sync-shiny-skills.sh [ref]`) und MAUI-DevFlow-Skills (`dotnet maui devflow skills update --scope project --target claude`). `.agents/skills` verweist für Codex darauf.
- `.config/dotnet-tools.json`: `maui` CLI mit `maui devflow` zum Bedienen der laufenden Debug-App (Visual Tree, Screenshots, Logs, Blazor über CDP).
- `.mcp.json` (Claude) und `.codex/config.toml` (Codex): Microsoft-Learn-Doku, für Claude zusätzlich context7.
- `.claude/skills/vereine-design/` (erzeugt aus vereine-web), `.claude/rules/design.md`, Subagent `.claude/agents/design-review.md` und Hooks in `.claude/hooks/`: halten Claude beim Designsystem.
- `CLAUDE.md`/`AGENTS.md`: Regeln und Einstieg.
