# SC-Cockpit – Projekt-Kontext & Arbeitsstand

## 1. Projekt-Überblick
- **Ziel:** Native Windows-Desktop-App (`SC-Cockpit`) als interaktives Touch-MFD für Star Citizen (für Zweitgerät/Touch-Laptop oder lokalen Touch-Zweitmonitor).
- **Tech-Stack:** C#, .NET 10, WPF, gRPC (`Google.Protobuf`, `Grpc.Net.Client`), `CommunityToolkit.Mvvm`, Windows DPAPI, Win32 Interop (`WS_EX_NOACTIVATE` / `WM_MOUSEACTIVATE` für Fokus-freies Klicken, `keybd_event` mit Scancode für Touch-VJoy-Reset).
- **Lokale Dateien:** `%AppData%\SC-Cockpit\layout.json` und `settings.json`.
- **Lokalisierung:** `LocalizationService` lädt `.json`-Sprachdateien aus dem `lang`-Ordner (unterstützt `_LanguageName` und Kommentare).

## 2. Was wir zuletzt umgesetzt haben

### Neue Default-Layouts (`Services\LayoutService.cs`)
- Beide Standard-Profile wurden komplett überarbeitet und auf **Englisch** umgestellt:
  - **`On-Foot` (6×5):** Gruppen `ENVIRONMENT` (External Temp, Gravity, Pressure, Radiation Rate), `STATS` (Client FPS, Server FPS) und `COMMANDS` (Light, Helmet); mittlere Vitals-Reihe (Temp, Thirst, Hunger, Puls); große Gauges unten (`O₂`, `HP`, `Med`).
  - **`Cockpit / Flight` (7×5):** Gruppe `FLIGHT & SYSTEMS` (Flight Ready, Toggle Power, Toggle Engines, Toggle Shields, Doors, Gear, VTOL, Coupled); rechts oben Client/Server FPS, Speed, Radar Ping, Hail Target; Mitte Lights, Night Vision, große `SHD`- & `HULL`-Gauges, `LANDED`-Status, ATC Landing & ATC Cargo; untere Leiste External Temp, Self Destruct, AnnunciatorPanel, EJECT, Request Docking.

### Flüssige Gauge-Animation (`Controls\RadialGauge.xaml.cs`)
- **Problem:** Schild- und Hüllen-Gauges ruckelten beim Laden/Entladen durch die diskreten gRPC-Updates.
- **Lösung:** Interne `AnimatedValueProperty` mit `DoubleAnimation` (250 ms, `CubicEase` `EaseOut`, `HandoffBehavior.SnapshotAndReplace`). Der Ring gleitet jetzt flüssig zur Zielposition, während `DisplayText` direkt den Live-Wert anzeigt.

### Dynamische `GroupFrame`-Größe (`AddWidgetWindow.xaml.cs` & `MainWindow.xaml.cs`)
- **Problem:** Gruppen-Rahmen waren fest auf max. `4×4` begrenzt.
- **Lösung:**
  - `UpdateSpanOptions(...)` in `AddWidgetWindow.xaml.cs` gibt für `GroupFrame` dynamisch `1` bis `profile.Columns - _col` bzw. `profile.Rows - _row` frei (alle anderen Widgets bleiben bei `1..4`).
  - In `MainWindow.xaml.cs` (`PlaceWidget`, `CanPlaceWidget`, `ShowDropPreview`) wurde das Clamp-Limit für `GroupFrame` entsprechend auf `profile.Columns` / `profile.Rows` angehoben.

### Touch-VJoy-Reset (`MainWindow.xaml.cs`)
- **Problem:** Windows-Touch-Emulation verschiebt beim Tippen auf dem Touch-Zweitmonitor sofort auf OS-/Treiber-Ebene den globalen Mauszeiger, wodurch im Star-Citizen-VJoy-Flugmodus das Fadenkreuz wegzog (auch bei leeren Flächen).
- **Verworfene Versuche:** `SaveCursorPos` / `RestoreCursorPos`, `RecenterCursorOnPrimaryScreen` und `WndProc`-Hooks (`WM_POINTERDOWN/UP`, `WM_LBUTTONDOWN/UP`) wurden verworfen und vollständig entfernt.
- **Funktionierende Lösung:**
  - Workaround über Star Citizens Keybinding *„Cycle mouse mode (VJoy / Relative)“*, belegt auf Taste **`8`**.
  - `SendCycleMouseModeKey()` sendet per `keybd_event` **2× Taste `8`** (`VK_8 = 0x38`, Hardware-Scancode **`SCAN_8 = 0x09`**, 50 ms Hold, 60 ms Pause dazwischen), um VJoy sauber zurückzusetzen.
  - **Remote-Schutz:** `SendCycleMouseModeKey()` prüft über `Vm.UseExternalServer` und `IsLocalHost(Vm.ServerHost)` (`127.0.0.1`, `::1`, `localhost`), ob die Verbindung lokal ist – auf einem zweiten PC/Tablet wird die Taste `8` komplett übersprungen.
  - Global über `BoardGrid.Background = Brushes.Transparent;` und `BoardGrid.PreviewTouchUp += (_, _) => SendCycleMouseModeKey();` angebunden (nur wenn `!IsEditMode`).

### `AddWidgetWindow.xaml(.cs)`
- **`CopyActions_Click` ergänzt:** Button zum Kopieren der geladenen Proto-Action-Liste in die Zwischenablage (`CopyActionsToClipboardCommand`).
- **Farb-Presets:** Auf **`WrapPanel`** umgestellt und auf **17 abgestimmte Cockpit-Farben** erweitert.
- **Kategorisierte Dropdowns:** `TelemetryPanel` (für `ActionToggle` & `StatusIndicator`) und `InfoPanel` mit `InfoKeyComboBox` (nur für `InfoReadout`).
- **Auto-Titel:** Wenn das Titelfeld leer ist, wird beim Auswählen (und beim Speichern) automatisch das übersetzte Label aus `TelemetryToggleCatalog` (`StatusIndicator`) bzw. `TelemetryInfoCatalog` (`InfoReadout`) übernommen.

### `Models\WidgetModels.cs`, `Models\TelemetryInfoCatalog.cs` & `ViewModels\MainViewModel.cs`
- `WidgetType` erweitert (`StatusIndicator`, `HungerGauge`, `ThirstGauge`, `InfoReadout`) und durch `JsonStringEnumConverter` abwärtskompatibel gehalten.
- `TelemetryInfoCatalog` für `InfoReadout`-Widgets: Performance (`client_fps`, `server_fps`), Navigation (`quantum_eta`, `quantum_distance`, `altitude`, `radar_altitude`, `heading`, `vsi`), Umgebung (`gravity`, `pressure`, `external_temp`, `radiation_rate`), Schiff & Flug (`g_force`, `speed`, `atmo_density`).
- `MainViewModel`: `HungerPercent`/`ThirstPercent`, `InfoValues` (`Dictionary<string, string>`), `FormatEta`/`FormatDistance`, direkte Anbindung an `types.proto`.

### `MainWindow.xaml.cs` (Widgets)
- `CreateBoundGauge(...)` für `HungerGauge` und `ThirstGauge`.
- `CreateStatusIndicator(...)`: Nicht klickbar (`IsHitTestVisible = false`), `#161B22` aus / `#1A222C` an, Inner Glow via `Border` + `BlurEffect` + `ClipToBounds = true`, kein `ON`/`OFF`-Text, kein LED-Punkt.
- `CreateInfoReadout(...)`: Ruhiges Karten-Design (`#161B22` + Akzent-Rahmen), kleines Label oben, große skalierende `Consolas`-Anzeige darunter (gebunden an `InfoValues[key]`).

### Veröffentlichungsstand
- **Version und Autor:** Version `0.1.0`, Autor `2five`; die Version wird in der Statusleiste angezeigt und in der Projektdatei gepflegt.
- **Setup:** `installer\SC-Cockpit.iss` erstellt ein Inno-Setup für Windows x64 ohne mitgeliefertes .NET. Es prüft die .NET 10 Desktop Runtime und bietet bei Bedarf den Microsoft-Download an. Installation und Deinstallation erfolgen pro Benutzer; Einstellungen bleiben erhalten.
- **Remote-Sicherheit:** In den Optionen erscheint auf Deutsch und Englisch eine Warnung: Passphrase und Telemetrie werden über die Remote-Verbindung unverschlüsselt übertragen.
- **Lizenz:** Von 2five verfasster Code wird unter PolyForm Noncommercial 1.0.0 angeboten; die RSI-SDK-Dateien und andere Drittanbieterkomponenten haben separate Bedingungen. Die Einhaltung der RSI-Bedingungen, insbesondere zu Telemetrie und Sicherheit, bleibt vor Veröffentlichung zu prüfen. Fremdlizenztexte und Hinweise liegen unter `third-party-licenses` und `THIRD-PARTY-NOTICES`.
- **GitHub:** `.gitignore` für lokale Dateien und Build-Ergebnisse ist vorhanden. GitHub-Build-Pipeline und Release sind noch offen.

## 3. UI- & Arbeits-Vorlieben (Was ich mag / was nicht)
- **Design – Gefällt mir:**
  - Ruhiges, einheitliches Dark-Cockpit-Design (`#161B22` / `#1A222C` Karten, feine Akzent-Rahmen).
  - Dezenter **Inner Glow** entlang der abgerundeten Widget-Kanten (`BlurEffect` + `ClipToBounds = true`).
  - Cleane, aufgeräumte Kacheln mit zentriertem Text.
  - Viele Farb-Presets in einem `WrapPanel`.
- **Design – Gefällt mir NICHT:**
  - Keine grell vollflächig leuchtenden Kacheln.
  - Keine `RadialGradientBrush`-Kreise mit dunklem/hellem Ring-Artefakt.

## 4. Offene Punkte / Ideen für später
- Optional: Die Action-Namen im neuen `Cockpit / Flight`-Default-Profil (`v_power_toggle_thrusters`, `v_power_toggle_shields`, `v_invoke_ping`, `v_target_hail`, `v_atc_loading_area_request`, `v_atc_docking_request`) beim Publish gegen die echte gRPC-Action-Liste abgleichen.
- Optional: Die Taste für den `Cycle mouse mode`-Workaround konfigurierbar in `OptionsWindow` / `settings.json` machen (derzeit fest auf `8` / Scancode `0x09`).
- Optional: `InfoPanel`-Label „Info-Wert:“ und den „Kopieren“-Button in `AddWidgetWindow.xaml` über `LocalizationService` (`de.json` / `en.json`) auslagern.
- Optional: `breathable_atmosphere` und `armistice_zone` aus `types.proto` in `TelemetryToggleCatalog` ergänzen.