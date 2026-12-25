# SC-Cockpit

**SC-Cockpit** is a native Windows desktop application built with .NET 10 and WPF that serves as an interactive touch MFD (Multi-Function Display) and telemetry dashboard for **Star Citizen**. It is designed to run either on a secondary touch device/laptop over your local network or directly on a local secondary touch monitor.

SC-Cockpit is an unofficial, independent community project and is not affiliated with, endorsed by, or supported by Roberts Space Industries (RSI) or Cloud Imperium Games (CIG). Star Citizen and related marks belong to their respective owners.

---

## Video

[![Watch the SC-Cockpit video on YouTube](https://img.youtube.com/vi/VHcMeYXWlU0/hqdefault.jpg)](https://www.youtube.com/watch?v=VHcMeYXWlU0)

---

## Screenshots

### Cockpit / Flight
![Cockpit / Flight](screenshots/flight.png)

### On-Foot
![On-Foot](screenshots/on-foot.png)

---

## Features

- **Real-Time Star Citizen Telemetry**
  - Connects directly to the official Star Citizen gRPC Telemetry API (`sc.game.telemetry.v1`).
  - Displays live actor vitals (Health, Oxygen, Hunger, Thirst, Body Temperature, Heart Rate, Intoxication/Med), environment metrics (External Temp, Gravity, Pressure, Radiation Rate), and performance stats (Client & Server FPS).
  - Monitors ship status including Speed, Shields, Hull, Hydrogen & Quantum Fuel, Master Modes, IFCS settings, and a 10-subsystem Annunciator Panel (`PWR`, `WPN`, `THR`, `SHLD`, `COOL`, `QDRV`, `RADR`, `PROX`, `HIT`, `MISL`).
- **Interactive Controls & Safety**
  - Action buttons, live state toggles (`ActionToggle`), and non-clickable status indicators (`StatusIndicator`) with subtle inner-glow feedback.
  - **Hold-to-Confirm Buttons** for critical actions like `EJECT` and `Self Destruct` to prevent accidental triggers.
- **Customizable Drag & Drop Profiles**
  - Fully editable grid layout with drag-and-drop repositioning, grouping frames (`GroupFrame`), and customizable accent colors.
  - **Automatic Profile Switching** based on game state (e.g., `On-Foot`, `Cockpit / Flight`, `EVA`, `Mining`, `Salvage`, `Quantum`, `Turret`, `Combat`).
  - Includes clean, English default layouts out of the box:
    - **On-Foot (6×5 grid):** Environment, Stats, Commands, Vitals, and large Oxygen/Health/Med gauges.
    - **Cockpit / Flight (7×5 grid):** Flight & Systems, Client/Server FPS, Speed, Radar Ping, Hail Target, large Shield/Hull gauges, Landed indicator, ATC controls, Annunciators, and emergency controls.
- **Focus-Free Touch Overlay**
  - Uses Win32 `WS_EX_NOACTIVATE` and `WM_MOUSEACTIVATE` so tapping buttons on a secondary monitor never steals window focus from Star Citizen.
  - Includes a built-in **Touch-VJoy-Reset** workaround (sends `2× 8` with hardware scancode `0x09` on touch release) that automatically disables itself on remote PC connections (`!UseExternalServer || localhost/127.0.0.1/::1`).
- **Smooth Animations**
  - Radial gauges use smooth `DoubleAnimation` easing so rapidly changing values like shields and hull glide smoothly without jittering.
- **Multi-Language Support**
  - Dynamic JSON-based localization (`lang/en.json`, `lang/de.json`).
- **Secure Local Storage**
  - Your telemetry passphrase is encrypted using Windows DPAPI and stored locally in `%AppData%\SC-Cockpit\settings.json`.

---

## Requirements

- **OS:** Windows 11, x64
- **Runtime:** [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Game:** Star Citizen with Telemetry enabled in the game options

---

## Installation

Download and run the Windows x64 setup from the project's releases. If the .NET 10 Desktop Runtime is missing, setup offers to open Microsoft's download page. Install the **Desktop Runtime** for Windows x64, then return to setup and try again.

Setup installs for the current Windows user without administrator rights. You can uninstall it from Windows Settings; your saved profiles and settings remain in `%AppData%\SC-Cockpit\`.

---

## Getting Started

1. **Enable Telemetry in Star Citizen**
   - Open **Options** → **Comms, FOIP, VR & Head Tracking**.
   - Set **Game Telemetry** to **Yes**, then copy the **Game Telemetry Passphrase**.
   - Set **Game Telemetry Actions** to **Yes** to allow SC-Cockpit buttons to trigger game actions.
   - *(Optional)* Enable **Game Telemetry Debug Info** to display **Client FPS** and **Server FPS**.
   - If SC-Cockpit runs on a second device, configure **Local Services Access** to allow connections from your local network. See the [official telemetry documentation](https://developers.robertsspaceindustries.com/sc/sdk/5.0.0/telemetry/) for details.
2. **Launch SC-Cockpit**
   - Open **Options** in the top-right corner.
   - Enter your **Passphrase**.
   - **Local Mode (default):** Connects to `http://127.0.0.1:2942`.
   - **External / Remote Mode:** Enable the toggle and enter the gaming PC's LAN IP and port (default `2942`). The connection sends the passphrase and telemetry unencrypted; use it only on a trusted network, not the public internet or an untrusted Wi-Fi network.
   - Click **Save**.
3. **Customize Your Layout**
   - Click **Edit** in the top bar to add, edit, move, or delete widgets and group frames.
   - Click **Options → Load Default Layout** at any time to restore the built-in `On-Foot` and `Cockpit / Flight` profiles.

---

## Configuration & Data

SC-Cockpit stores its settings locally in `%AppData%\SC-Cockpit\`:
- `settings.json` – Language, connection mode, host/port, and DPAPI-encrypted passphrase.
- `layout.json` – Custom profiles, grid dimensions, and widget definitions.

The app receives telemetry from the configured Star Citizen service to display the dashboard and select profiles. Telemetry is processed in memory; the app does not save a telemetry history. In external mode, the passphrase and telemetry travel unencrypted between the game PC and the device running SC-Cockpit and may be readable by others on the network.

Settings and layouts remain on the device until removed, including after uninstalling. To delete them and the saved passphrase, close the app and delete `%AppData%\SC-Cockpit\`. The app uses defaults on its next start and recreates files as needed.

---

## Support & Privacy

For technical support, open a [GitHub issue](https://github.com/2five/SC-Cockpit/issues). Issues are public; do not include passphrases or personal information. For privacy questions, email [gwsascha@online.de](mailto:gwsascha@online.de).

---

## Tech Stack

- **C# / .NET 10 / WPF**
- **gRPC** (`Google.Protobuf`, `Grpc.Net.Client`)
- **CommunityToolkit.Mvvm**
- **Win32 Interop & Windows DPAPI**

---

## Building the installer

Install the .NET 10 SDK and [Inno Setup 7](https://jrsoftware.org/isdl.php). From the repository root in PowerShell, run:

```powershell
dotnet publish .\SC-Cockpit\SC-Cockpit.csproj -c Release -r win-x64 --self-contained false
& 'C:\Program Files\Inno Setup 7\ISCC.exe' .\installer\SC-Cockpit.iss
```

Adjust the compiler path if Inno Setup is installed elsewhere. The framework-dependent installer is written to `artifacts\` and does not bundle .NET. Re-publish before compiling a new installer.

### Automated releases

Every push to `main` triggers the Windows release workflow. It combines the project's `major.minor.0` base version with the workflow run number as the patch number, builds a framework-dependent x64 installer, and publishes it as a GitHub Release tagged `v<version>`. For example, the first workflow run with base `0.1.0` produces `0.1.1`. The project file remains unchanged; local builds use its base version.

Failed runs can leave gaps in patch numbers. Re-running a workflow uses the same number; if its tag already exists, the workflow stops rather than replacing that release. If publishing fails after creating the tag, inspect any draft release and tag before removing them and retrying. Changing the major or minor base does not reset the run number. GitHub Actions must be enabled and allowed to write repository contents.

---

## Notes

- **Touch-VJoy-Reset:** To prevent touch taps on a local secondary monitor from pulling the VJoy cursor off-center, bind **Cycle mouse mode (VJoy / Relative)** to key **`8`** in Star Citizen. This workaround runs strictly in local mode and is automatically skipped on remote connections.
- **Fullscreen:** Press **`F11`** or use the fullscreen button in the top bar to expand SC-Cockpit across the current monitor.

---

## License

Copyright (c) 2026 2five. Code authored by 2five is offered under the [PolyForm Noncommercial License 1.0.0](LICENSE). This is a source-available license, not an OSI-approved open-source license.

The Star Citizen SDK telemetry schemas and other third-party components have separate licenses. RSI's terms apply to its materials and impose additional conditions on integrations, including telemetry and security; PolyForm does not replace them. The application's compliance with those conditions has not yet been established. See [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES).