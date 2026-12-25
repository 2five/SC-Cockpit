# AGENTS.md – SC-Cockpit

Dieses Dokument enthält die verbindlichen Architektur-, UI-, Design- und Arbeitsregeln für **SC-Cockpit**. Jeder KI-Agent oder Entwickler muss diese Vorgaben bei Änderungen im Projekt beachten.

---

## 1. Projekt-Überblick & Tech-Stack
- **Ziel:** Native Windows-Desktop-Application (`SC-Cockpit`) als interaktives Touch-MFD für **Star Citizen** (optimiert für Zweitgerät / Touch-Laptop oder lokalen Touch-Zweitmonitor).
- **Sprache & Framework:** C#, .NET 10, WPF
- **Wichtige Bibliotheken / APIs:**
  - gRPC (`Google.Protobuf`, `Grpc.Net.Client`) – Protokolldefinitionen in `Protos\sc\game\telemetry\v1\`
  - MVVM (`CommunityToolkit.Mvvm` mit `[ObservableProperty]` und `[RelayCommand]`)
  - Windows DPAPI (für verschlüsselte Speicherung der Passphrase)
  - Win32 Interop (`WS_EX_NOACTIVATE`, `WM_MOUSEACTIVATE`, `MonitorFromWindow`, `GetMonitorInfo`, `keybd_event` mit Scancode für Touch-VJoy-Reset)
- **Lokale Benutzerdaten:**
  - `%AppData%\SC-Cockpit\layout.json` (Profile, Grid-Größen, Widgets)
  - `%AppData%\SC-Cockpit\settings.json` (Sprache, Server-Host/Port, Passphrase)

---

## 2. Verzeichnis- & Dateistruktur
```text
SC-Cockpit/
├── Controls/
│   ├── HoldConfirmButton.xaml(.cs)   # Aufladender Sicherheits-Button (z. B. Eject, Self-Destruct)
│   └── RadialGauge.xaml(.cs)         # Rundes, animiertes Gauge-Control (Health, Oxygen, Hunger, Thirst, Shield, Hull, Intox)
├── lang/
│   ├── de.json                       # Deutsche Sprachdatei
│   └── en.json                       # Englische Sprachdatei
├── Models/
│   ├── TelemetryInfoCatalog.cs       # Katalog für InfoReadout-Widgets (Key, CategoryKey, LabelKey, Unit)
│   ├── TelemetryToggleCatalog.cs     # Katalog für Live-Toggle-/Status-Widgets (~38 Zustände aus types.proto)
│   └── WidgetModels.cs               # WidgetType-Enum, WidgetItem, CockpitProfile, CockpitLayout
├── Protos/
│   └── sc/game/telemetry/v1/
│       ├── api.proto                 # gRPC-Service-Definition
│       └── types.proto               # Alle Telemetrie-Messages & Enums (Quelle der Wahrheit!)
├── Services/
│   ├── ActionCatalog.cs              # Aufbereitung & Kategorisierung der Proto-Actions
│   ├── AppSettings.cs                # Laden/Speichern von settings.json inkl. DPAPI
│   ├── LayoutService.cs              # Laden/Speichern von layout.json + englische Default-Profile (On-Foot 6x5, Flight 7x5)
│   ├── LocalizationService.cs        # Lädt dynamisch alle *.json im lang/-Ordner (_LanguageName, Kommentare)
│   └── TelemetryService.cs           # gRPC-Client, Stream-Handling & TriggerActionAsync
├── ViewModels/
│   └── MainViewModel.cs              # Zentrales ViewModel (Live-Daten, ToggleStates, InfoValues, Profile, EditMode)
├── AddWidgetWindow.xaml(.cs)         # Dialog zum Erstellen & Bearbeiten von Widgets (inkl. Copy-Button & dynamischer GroupFrame-Größe)
├── App.xaml                          # App-Einstiegspunkt
├── AssemblyInfo.cs
├── MainWindow.xaml(.cs)              # Hauptfenster, Custom Titlebar, Grid-Board, Drag & Drop, Fullscreen, Touch-VJoy-Reset
├── OptionsWindow.xaml(.cs)           # Einstellungen (Sprache, Verbindung, Passphrase, Reset)
└── SC-Cockpit_Kontext.md             # Aktueller Entwicklungsstand & Notizen
```

---

## 3. Verbindliche Architektur-Regeln („Nicht brechen!“)

### A. Fokus-freies Overlay-Verhalten (Win32)
- In `MainWindow.xaml.cs` dürfen `WS_EX_NOACTIVATE` (`0x08000000`) und die `WndProc`-Behandlung von `WM_MOUSEACTIVATE` (`MA_NOACTIVATE`) **nicht entfernt oder verändert** werden. Touch-Klicks auf dem MFD dürfen Star Citizen niemals den Windows-Fokus stehlen.
- **Keine** `SetCursorPos`-/Maus-Reset-Hooks für Touch in `WndProc` (`WM_LBUTTONDOWN`, `WM_POINTERDOWN` etc.) einbauen: Windows verschiebt den Mauszeiger bei Touch bereits auf Treiber-Ebene vorher, und solche Hooks blockieren zudem normale Mausklicks auf UI-Elemente (z. B. den Fullscreen-Button).

### B. Touch-VJoy-Reset (Workaround für Touch-Zweitmonitor)
- Die Star-Citizen-gRPC-API bietet keinen Befehl zum Zentrieren der Maus oder von VJoy.
- Stattdessen wird der Workaround über `Cycle mouse mode (VJoy / Relative)` (belegt auf Taste `8`) genutzt:
  - `SendCycleMouseModeKey()` in `MainWindow.xaml.cs` sendet per `keybd_event` **2× Taste `8`** (`VK_8 = 0x38`, Hardware-Scancode `SCAN_8 = 0x09` – **Scancode ist zwingend**, da Star Citizen sonst den Tastendruck ignoriert).
  - **Nur lokal aktiv:** Wird nur ausgeführt, wenn `SC-Cockpit` lokal auf demselben PC wie Star Citizen läuft (`!Vm.UseExternalServer || IsLocalHost(Vm.ServerHost)` mit Prüfung auf `127.0.0.1`, `::1`, `localhost` oder leer). Bei Remote-Verbindungen werden keine Tastendrücke gesendet.
  - Auslösung erfolgt global und ausschließlich bei Touch-Eingaben über `BoardGrid.PreviewTouchUp += (_, _) => SendCycleMouseModeKey();` (sowohl im Fenster- als auch im Fullscreen-Modus, aktiv nur wenn `!IsEditMode`).
  - **`BoardGrid.Background = Brushes.Transparent;` muss gesetzt bleiben**, damit WPF-Hit-Testing auch Berührungen auf leeren Flächen erkennt.
  - Keine doppelten Event-Handler an einzelnen `ActionButton`- oder `HoldConfirmButton`-Instanzen für `SendCycleMouseModeKey()` ergänzen.

### C. JSON- & Layout-Kompatibilität
- `WidgetType` (und andere gespeicherte Enums) müssen `[JsonConverter(typeof(JsonStringEnumConverter))]` behalten. Dadurch können Enum-Einträge umsortiert oder ergänzt werden, ohne bestehende `layout.json`-Dateien zu beschädigen.
- Bei `GroupFrame`-Widgets:
  - Sie liegen immer auf `ZIndex = 0`.
  - Das Titel-Badge liegt als eigenes Element auf `ZIndex = 12`.
  - Kind-Widgets in der obersten Zeile einer Gruppe erhalten `topMargin = 10` (sonst `6`), damit das Titel-Badge nicht überdeckt wird.
  - **Dynamische Größe:** `GroupFrame` darf bis zur vollen verbleibenden Grid-Größe des aktiven Profils skalieren (`profile.Columns - _col` bzw. `profile.Rows - _row` in `AddWidgetWindow.xaml.cs` sowie `Math.Clamp(..., 1, profile.Columns/Rows)` in `MainWindow.xaml.cs`). Alle anderen Widgets bleiben bei `1..4`.

### D. Zentrale Telemetrie-Bindung
- **Booleans / Zustände (`ActionToggle` & `StatusIndicator`):**
  - Immer in `Models\TelemetryToggleCatalog.cs` definieren.
  - In `MainViewModel.cs` über `UpdateToggle(key, value, ref togglesChanged)` ins `ToggleStates`-Dictionary schreiben.
  - UI-Bindung erfolgt über `ToggleStates[{item.TelemetryKey}]`.
- **Zahlen / Texte (`InfoReadout`):**
  - Immer in `Models\TelemetryInfoCatalog.cs` definieren.
  - In `MainViewModel.cs` über `UpdateInfo(key, value, ref infoChanged)` ins `InfoValues`-Dictionary schreiben.
  - UI-Bindung erfolgt über `InfoValues[{item.TelemetryKey}]`.
- **Quelle der Wahrheit:** Feldnamen und Typen immer direkt gegen `Protos\sc\game\telemetry\v1\types.proto` prüfen.
- **Debug-/FPS-Hinweis:** `frame.Game.Debug` (`client_fps`, `server_fps`) wird vom Spiel nur gesendet, wenn `server.game.telemetry.debug.displayinfo` aktiv ist – bei `null` immer `"-"` anzeigen.

### E. Dynamische Lokalisierung
- Keine hartkodierten UI-Texte für neue Oberflächen-Elemente einführen.
- Alle neuen Strings über `LocalizationService.Current["Key"]` bzw. in XAML über `{Binding [Key], Source={x:Static svc:LocalizationService.Current}}` einbinden.
- Neue Keys immer gleichzeitig in `lang\de.json` **und** `lang\en.json` ergänzen.

### F. `AddWidgetWindow`-Logik
- `TypeComboBox` nutzt `Enum.GetValues(typeof(WidgetType))` – die Reihenfolge im Enum bestimmt die Reihenfolge im Dropdown (`StatusIndicator` steht oben bei den Action-Widgets).
- `TelemetryPanel` ist sichtbar für `ActionToggle` und `StatusIndicator`.
- `InfoPanel` ist nur sichtbar für `InfoReadout`.
- `UpdateSpanOptions(...)` setzt `ColSpanComboBox` und `RowSpanComboBox` dynamisch: für `GroupFrame` bis `profile.Columns - _col` / `profile.Rows - _row`, für alle anderen Widgets `1..4`.
- **Auto-Titel:** Wenn `TitleBox.Text` leer ist, wird beim Auswählen (und beim Speichern) automatisch das übersetzte Label aus dem jeweiligen Katalog übernommen.
- **Actions exportieren:** `CopyActions_Click` ruft `CopyActionsToClipboardCommand` auf, um die geladene Action-Liste bequem in die Zwischenablage zu kopieren.
- **Farb-Presets:** Bleiben in einem `WrapPanel` mit den 17 abgestimmten Cockpit-Farben.

---

## 4. UI- & Design-Richtlinien

### Farbpalette (Dark Cockpit)
- Fensterhintergrund: `#0D1117` (Board) / `#0B0F14` (Dialoge)
- Top-Bar: `#12171D`, Trennlinie `#263445`
- Karten-Hintergrund (Buttons / Status / Info): `#161B22` (inaktiv/ruhig), `#1A222C` / `#1E2631` (aktiv)
- Standard-Rahmen (inaktiv): `#263445` / `#30363D`
- Sekundärtext / Labels: `#8B949E`
- Primärtext: `#E6EDF3` / `Brushes.White`
- Monospace-Werte: `Consolas`

### Widget-Design-Regeln (Was gewünscht ist / was NICHT)
- **RadialGauge:**
  - Nutzt eine interne `AnimatedValueProperty` mit `DoubleAnimation` (250 ms, `CubicEase` `EaseOut`), damit Ring-Änderungen (z. B. Schild laden/entladen) flüssig gleiten statt zu springen.
- **StatusIndicator:**
  - Nicht klickbar (`IsHitTestVisible = false`).
  - Gleiche Kartenfarbe wie andere Buttons (`#161B22` aus / `#1A222C` an).
  - Aktiver Zustand mit dezentem **Inner Glow** entlang der abgerundeten Kanten (`Border` + `BlurEffect` + `ClipToBounds = true` auf dem äußeren `Border`).
  - **Kein** `ON`/`OFF`-Text.
  - **Kein** zusätzlicher LED-Punkt.
  - Nur zentrierter Großbuchstaben-Titel (`ToUpperInvariant()`).
- **InfoReadout:**
  - Ruhige Karte (`#161B22`) mit Akzent-Rahmen (`BorderThickness = 1.5`), kleinem Label oben, großer skalierender `Consolas`-Zahl (`Viewbox`).
- **Zu vermeiden:**
  - Keine vollflächig grell leuchtenden Kacheln oder harten Außen-Schatten um ganze Karten.
  - Keine `RadialGradientBrush`-Kreise mit sichtbaren Ring-/Alpha-Artefakten.

---

## 5. Build- & Arbeitsweise
- **Build:** .NET 10 WPF (Visual Studio `Strg + S` / `F5` oder `dotnet build`). gRPC-Klassen werden automatisch aus `Protos\sc\game\telemetry\v1\*.proto` generiert.
- **Zusammenarbeit mit dem Nutzer:**
  - Bei Änderungen an mehreren Dateien oder größeren Blöcken bevorzugt **komplette Dateien zum 1:1-Ersetzen** ausgeben.
  - Pragmatisch und direkt arbeiten – keine unnötigen Rückfragen bei offensichtlichen Details.
  - Bei neuen Telemetrie-Features immer zuerst in `types.proto` nachsehen, dann Katalog → `MainViewModel` → `MainWindow` → `AddWidgetWindow` → `lang/*.json` durchziehen.