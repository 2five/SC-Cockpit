using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sc.Game.Telemetry.V1;
using SC_Cockpit.Models;
using SC_Cockpit.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace SC_Cockpit.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly TelemetryService _telemetry = new();

    [ObservableProperty] private string _passphrase = string.Empty;
    [ObservableProperty] private string _connectionState = "Getrennt";
    [ObservableProperty] private string _gameState = "-";
    [ObservableProperty] private string _playerName = "-";
    [ObservableProperty] private string _locationText = "-";
    [ObservableProperty] private string _uecBalance = "-";
    [ObservableProperty] private string _healthText = "-";
    [ObservableProperty] private string _vehicleName = "Kein Fahrzeug";
    [ObservableProperty] private string _speedText = "-";
    [ObservableProperty] private string _lastActionResult = string.Empty;
    [ObservableProperty] private ulong _sequence;

    [ObservableProperty] private double _healthPercent = 100;
    [ObservableProperty] private string _healthPercentText = "100%";

    [ObservableProperty] private double _bodyTemp = 36.6;
    [ObservableProperty] private string _bodyTempText = "36°C";

    [ObservableProperty] private double _heartRate = 60;
    [ObservableProperty] private string _heartRateText = "60 bpm";

    [ObservableProperty] private double _oxygenPercent = 100;
    [ObservableProperty] private string _oxygenPercentText = "100%";

    [ObservableProperty] private double _intoxPercent = 0;
    [ObservableProperty] private string _intoxPercentText = "0%";
    [ObservableProperty] private double _hungerPercent = 100;
    [ObservableProperty] private string _hungerPercentText = "100%";

    [ObservableProperty] private double _thirstPercent = 100;
    [ObservableProperty] private string _thirstPercentText = "100%";

    // Treibstoff (FuelReadout)
    [ObservableProperty] private double _hydroFuelPercent = 100;
    [ObservableProperty] private string _hydroFuelText = "100%";
    [ObservableProperty] private double _quantumFuelPercent = 100;
    [ObservableProperty] private string _quantumFuelText = "-";
    [ObservableProperty] private bool _hasQuantumFuel;

    // AnnunciatorPanel (10 Subsysteme)
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annPwr;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annWpn;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annThr;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annShld;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annCool;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annQdrv;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annRadr;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annProx;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annHit;
    [ObservableProperty] private VehicleAnnunciator.Types.AnnunciatorState _annMisl;

    // Zentraler Live-Status-Speicher für alle Toggle-Widgets
    private Dictionary<string, bool> _toggleStates = TelemetryToggleCatalog.All.ToDictionary(x => x.Key, _ => false);
    public IReadOnlyDictionary<string, bool> ToggleStates => _toggleStates;

    // Zentraler Live-Speicher für alle InfoReadout-Widgets
    private readonly Dictionary<string, string> _infoValues = TelemetryInfoCatalog.All.ToDictionary(x => x.Key, _ => "-");
    public IReadOnlyDictionary<string, string> InfoValues => _infoValues;

    public ObservableCollection<TriggerableAction> Actions { get; } = new();

    [ObservableProperty]
    private string _actionsInfo = "Noch nicht geladen";

    public string CurrentLanguage => _settings.Language;
    public bool UseExternalServer => _settings.UseExternalServer;
    public string ServerHost => _settings.ServerHost;
    public int ServerPort => _settings.ServerPort;

    public void SetLanguage(string langCode)
    {
        _settings.Language = langCode;
        _settings.Save();
        LocalizationService.Current.SetLanguage(langCode);
        ProfileChanged?.Invoke();
    }

    public void UpdateConnectionSettings(bool useExternal, string host, int port, string passphrase)
    {
        _settings.UseExternalServer = useExternal;
        _settings.ServerHost = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();
        _settings.ServerPort = port is > 0 and <= 65535 ? port : 2942;
        _settings.SetPassphrase(passphrase);
        _settings.Save();

        Passphrase = passphrase;

        if (!string.IsNullOrWhiteSpace(passphrase))
            _telemetry.Start(passphrase.Trim(), _settings.GetServerAddress());
        else
            Disconnect();
    }

    [RelayCommand]
    private async Task LoadActionsAsync()
    {
        try
        {
            var list = await _telemetry.ListActionsAsync();
            Actions.Clear();

            foreach (var action in list.OrderBy(a => a.Category).ThenBy(a => a.ActionName))
            {
                Actions.Add(action);
            }

            ActionsInfo = $"{Actions.Count} Actions geladen";
        }
        catch (Exception ex)
        {
            ActionsInfo = $"Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TriggerActionAsync(string? actionName)
    {
        if (string.IsNullOrEmpty(actionName))
            return;

        try
        {
            var res = await _telemetry.TriggerActionAsync(actionName);
            LastActionResult = res is null
                ? LocalizationService.Current["Status_Disconnected"]
                : $"{actionName} → {res.Status} {res.Message}";
        }
        catch (Exception ex)
        {
            LastActionResult = $"Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CopyActionsToClipboard()
    {
        if (Actions.Count == 0)
        {
            ActionsInfo = "Keine Actions zum Kopieren geladen";
            return;
        }

        var sb = new StringBuilder();
        foreach (var action in Actions)
        {
            sb.AppendLine($"{action.Category} | {action.ActionName} | Holdable: {action.Holdable}");
        }

        Clipboard.SetText(sb.ToString());
        ActionsInfo = $"{Actions.Count} Actions in Zwischenablage kopiert!";
    }

    public MainViewModel()
    {
        LocalizationService.Current.SetLanguage(_settings.Language);
        ConnectionState = LocalizationService.Current["Status_Disconnected"];

        _telemetry.ConnectionStateChanged += state =>
        {
            Application.Current?.Dispatcher.BeginInvoke(() => ConnectionState = state);
        };

        _telemetry.FrameReceived += OnFrameReceived;

        Passphrase = _settings.GetPassphrase();
        if (!string.IsNullOrWhiteSpace(Passphrase))
        {
            _telemetry.Start(Passphrase.Trim(), _settings.GetServerAddress());
        }

        AutoSwitchEnabled = Layout.AutoSwitchEnabled;
        foreach (var p in Layout.Profiles)
            Profiles.Add(p);

        ActiveProfile = Profiles.FirstOrDefault(p => p.Id == Layout.ActiveProfileId)
                        ?? Profiles.FirstOrDefault();
    }

    private void UpdateToggle(string key, bool value, ref bool changed)
    {
        if (_toggleStates.TryGetValue(key, out var oldVal) && oldVal == value)
            return;

        _toggleStates[key] = value;
        changed = true;
    }

    private void UpdateInfo(string key, string value, ref bool changed)
    {
        if (_infoValues.TryGetValue(key, out var oldVal) && oldVal == value)
            return;

        _infoValues[key] = value;
        changed = true;
    }

    private static string FormatEta(float seconds)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private static string FormatDistance(double meters)
    {
        if (meters >= 1_000_000)
            return $"{meters / 1_000_000.0:0.0} Mm";
        if (meters >= 1_000)
            return $"{meters / 1_000.0:0.0} km";
        return $"{meters:0} m";
    }

    private void OnFrameReceived(TelemetryStreamResponse frame)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            bool togglesChanged = false;
            bool infoChanged = false;

            if (frame.Header is not null)
                Sequence = frame.Header.Sequence;

            if (frame.Game is not null)
            {
                GameState = $"{frame.Game.State} (Menü: {frame.Game.MenuOpen})";

                var dbg = frame.Game.Debug;
                UpdateInfo("client_fps", dbg is not null ? $"{dbg.Fps:0}" : "-", ref infoChanged);
                UpdateInfo("server_fps", dbg?.Server is not null ? $"{dbg.Server.Fps:0.0}" : "-", ref infoChanged);
            }

            if (frame.Actor is not null)
            {
                var state = frame.Actor.State;
                if (state is not null)
                {
                    PlayerName = string.IsNullOrEmpty(state.PlayerName) ? "-" : state.PlayerName;
                    UecBalance = $"{state.UecBalance:N0} aUEC";

                    if (state.Location?.Hierarchy.Count > 0)
                        LocationText = state.Location.Hierarchy[^1].DisplayName;
                    else
                        LocationText = "Unbekannt";
                }

                if (frame.Actor.Vitals?.Health is not null)
                {
                    var hp = frame.Actor.Vitals.Health;
                    HealthText = $"{hp.Current:0} / {hp.Max:0}";
                }

                var v = frame.Actor.Vitals;

                if (v is not null)
                {
                    if (v.Health is not null && v.Health.Max > 0)
                    {
                        double pct = v.Health.Current / v.Health.Max * 100.0;
                        HealthPercent = pct;
                        HealthPercentText = $"{pct:0}%";
                    }

                    if (v.BodyTemperature is not null)
                    {
                        BodyTemp = v.BodyTemperature.Current;
                        BodyTempText = $"{v.BodyTemperature.Current:0}°C";
                    }

                    HeartRate = v.HeartRate;
                    HeartRateText = $"{v.HeartRate:0} bpm";

                    if (v.Oxygen is not null && v.Oxygen.Max > 0)
                    {
                        double pct = v.Oxygen.Current / v.Oxygen.Max * 100.0;
                        OxygenPercent = pct;
                        OxygenPercentText = $"{pct:0}%";
                    }

                    double intox = Math.Clamp(v.IntoxicationLevel / 3.0 * 100.0, 0, 100);
                    IntoxPercent = intox;
                    IntoxPercentText = $"{intox:0}%";

                    if (v.Hunger is not null && v.Hunger.Max > 0)
                    {
                        double pct = Math.Clamp(v.Hunger.Current / v.Hunger.Max * 100.0, 0, 100);
                        HungerPercent = pct;
                        HungerPercentText = $"{pct:0}%";
                    }

                    if (v.Thirst is not null && v.Thirst.Max > 0)
                    {
                        double pct = Math.Clamp(v.Thirst.Current / v.Thirst.Max * 100.0, 0, 100);
                        ThirstPercent = pct;
                        ThirstPercentText = $"{pct:0}%";
                    }

                    UpdateInfo("gravity", $"{v.Gravity:0.00} G", ref infoChanged);
                    UpdateInfo("pressure", $"{v.Pressure:0.00} atm", ref infoChanged);
                }

                if (frame.Actor.Environment is not null)
                {
                    var env = frame.Actor.Environment;
                    UpdateInfo("external_temp", $"{env.ExternalTemperature:0.0} °C", ref infoChanged);
                    UpdateInfo("radiation_rate", $"{env.AmbientRadiationRate:0.0}", ref infoChanged);
                }
            }

            if (frame.Vehicle?.State is not null)
            {
                var vs = frame.Vehicle.State;
                VehicleName = string.IsNullOrEmpty(vs.Name) ? vs.ClassName : vs.Name;

                // Fahrzeug & Türen
                UpdateToggle("lights", vs.LightsEnabled, ref togglesChanged);
                UpdateToggle("doors_open", vs.Doors?.OpenState == VehicleDoorState.Types.DoorOpenState.Opened, ref togglesChanged);
                UpdateToggle("doors_locked", vs.Doors?.LockState == VehicleDoorState.Types.DoorLockState.Locked, ref togglesChanged);

                // Flugzustand
                var fs = vs.Flight?.State;
                UpdateToggle("gear", fs?.Gear == VehicleComponentDeploymentState.Deployed, ref togglesChanged);
                UpdateToggle("vtol", fs?.Vtol == VehicleComponentDeploymentState.Deployed, ref togglesChanged);
                UpdateToggle("is_landed", fs?.IsLanded ?? false, ref togglesChanged);
                UpdateToggle("transformation", fs?.Transformation == VehicleComponentDeploymentState.Deployed, ref togglesChanged);

                // Energie / Power
                var pwr = vs.Power;
                UpdateToggle("powerplants", pwr?.Powerplants ?? false, ref togglesChanged);
                UpdateToggle("engines", pwr?.Engines ?? false, ref togglesChanged);
                UpdateToggle("weapons", pwr?.Weapons ?? false, ref togglesChanged);
                UpdateToggle("coolers", pwr?.Coolers ?? false, ref togglesChanged);
                UpdateToggle("life_support", pwr?.LifeSupport ?? false, ref togglesChanged);
                UpdateToggle("gravity_generators", pwr?.GravityGenerators ?? false, ref togglesChanged);
                UpdateToggle("sensors", pwr?.Sensors ?? false, ref togglesChanged);
                UpdateToggle("shield_generators", pwr?.ShieldGenerators ?? false, ref togglesChanged);
                UpdateToggle("shield_emitters", pwr?.ShieldEmitters ?? false, ref togglesChanged);

                // IFCS / Flugsysteme
                var set = vs.Flight?.Settings;
                UpdateToggle("coupled", set?.IfcsCoupled?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_esp", set?.IfcsEsp?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_gravity_compensation", set?.IfcsGravityCompensation?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_g_safe", set?.IfcsGSafe?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_cruise_mode", set?.IfcsCruiseMode?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_speed_limiter", set?.IfcsSpeedLimiter?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_proximity_assist", set?.IfcsProximityAssist?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_proximity_assist_landing", set?.IfcsProximityAssistLanding?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_stability", set?.IfcsStability?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_core", set?.IfcsCore?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_wind_compensation", set?.IfcsWindCompensation?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_command_behaviour", set?.IfcsCommandBehaviour?.Active ?? false, ref togglesChanged);
                UpdateToggle("ifcs_spacebreak_enables_boost", set?.IfcsSpacebreakEnablesBoost ?? false, ref togglesChanged);
                UpdateToggle("ifcs_g_safe_disabled_by_boost", set?.IfcsGSafeDisabledByBoost ?? false, ref togglesChanged);
                UpdateToggle("flight_light_amplification", set?.FlightLightAmplification ?? false, ref togglesChanged);

                // Master Mode
                var mm = vs.MasterMode;
                UpdateToggle("mm_scm", mm?.Mode == VehicleMasterMode.Scm, ref togglesChanged);
                UpdateToggle("mm_nav", mm?.Mode == VehicleMasterMode.Navigation, ref togglesChanged);
                UpdateToggle("mm_stealth", mm?.Mode == VehicleMasterMode.Stealth, ref togglesChanged);
                UpdateToggle("mm_spooled", mm?.Spooled ?? false, ref togglesChanged);

                // Quantum Travel
                var qt = vs.QuantumTravel;
                UpdateInfo("quantum_eta", qt?.HasEtaSeconds == true ? FormatEta(qt.EtaSeconds) : "-", ref infoChanged);
                UpdateInfo("quantum_distance", qt?.HasRemainingDistanceM == true ? FormatDistance(qt.RemainingDistanceM) : "-", ref infoChanged);

                if (vs.Flight?.Instruments is not null)
                {
                    var inst = vs.Flight.Instruments;
                    SpeedText = $"{inst.Speed:0.0} m/s";

                    UpdateInfo("speed", $"{inst.Speed:0.0} m/s", ref infoChanged);
                    UpdateInfo("altitude", inst.HasAltitude ? $"{inst.Altitude:0} m" : "-", ref infoChanged);
                    UpdateInfo("radar_altitude", $"{inst.RadarAltitude:0} m", ref infoChanged);
                    UpdateInfo("heading", $"{inst.Heading:0}°", ref infoChanged);
                    UpdateInfo("vsi", $"{inst.VerticalSpeedIndicator:0.0} m/s", ref infoChanged);
                    UpdateInfo("atmo_density", $"{inst.AtmosphericDensity:0.00}", ref infoChanged);
                    UpdateInfo("g_force", inst.GMeter is not null ? $"{inst.GMeter.Current:0.0} G" : "-", ref infoChanged);

                    UpdateToggle("boost_engaged", inst.Boost?.Engaged ?? false, ref togglesChanged);
                    UpdateToggle("boost_critical", inst.Boost?.Critical ?? false, ref togglesChanged);

                    HydroFuelPercent = Math.Clamp(inst.HydrogenFuel * 100.0, 0, 100);
                    HydroFuelText = $"{HydroFuelPercent:0}%";

                    if (inst.HasQuantumFuel)
                    {
                        HasQuantumFuel = true;
                        QuantumFuelPercent = Math.Clamp(inst.QuantumFuel * 100.0, 0, 100);
                        QuantumFuelText = $"{QuantumFuelPercent:0}%";
                    }
                    else
                    {
                        HasQuantumFuel = false;
                        QuantumFuelPercent = 0;
                        QuantumFuelText = "-";
                    }
                }

                if (vs.Annunciators is not null)
                {
                    var a = vs.Annunciators;
                    AnnPwr = a.Pwr;
                    AnnWpn = a.Wpn;
                    AnnThr = a.Thr;
                    AnnShld = a.Shld;
                    AnnCool = a.Cool;
                    AnnQdrv = a.Qdrv;
                    AnnRadr = a.Radr;
                    AnnProx = a.Prox;
                    AnnHit = a.Hit;
                    AnnMisl = a.Misl;
                }

                if (vs.Shields is not null)
                {
                    ShieldPercent = vs.Shields.Level * 100.0;
                    ShieldPercentText = $"{ShieldPercent:0}%";
                }

                if (vs.HasHealth)
                {
                    HullPercent = vs.Health * 100.0;
                    HullPercentText = $"{HullPercent:0}%";
                }
            }
            else
            {
                VehicleName = "Kein Fahrzeug";
                SpeedText = "-";
                HydroFuelPercent = 0;
                HydroFuelText = "-";
                HasQuantumFuel = false;
                QuantumFuelPercent = 0;
                QuantumFuelText = "-";

                UpdateInfo("speed", "-", ref infoChanged);
                UpdateInfo("altitude", "-", ref infoChanged);
                UpdateInfo("radar_altitude", "-", ref infoChanged);
                UpdateInfo("heading", "-", ref infoChanged);
                UpdateInfo("vsi", "-", ref infoChanged);
                UpdateInfo("atmo_density", "-", ref infoChanged);
                UpdateInfo("g_force", "-", ref infoChanged);
                UpdateInfo("quantum_eta", "-", ref infoChanged);
                UpdateInfo("quantum_distance", "-", ref infoChanged);

                AnnPwr = AnnWpn = AnnThr = AnnShld = AnnCool =
                AnnQdrv = AnnRadr = AnnProx = AnnHit = AnnMisl =
                    VehicleAnnunciator.Types.AnnunciatorState.Unspecified;

                foreach (var def in TelemetryToggleCatalog.All)
                {
                    if (def.Category != "Waffen & Turret")
                        UpdateToggle(def.Key, false, ref togglesChanged);
                }
            }

            // Waffen & Turret
            var ws = frame.Weapons?.Settings;
            UpdateToggle("staggered_fire", ws?.StaggeredFire ?? false, ref togglesChanged);
            UpdateToggle("gimbals_locked", ws?.GimbalsLocked ?? false, ref togglesChanged);
            UpdateToggle("use_lag_pips", ws?.UseLagPips ?? false, ref togglesChanged);
            UpdateToggle("use_single_pips", ws?.UseSinglePips ?? false, ref togglesChanged);
            UpdateToggle("use_fading_pips", ws?.UseFadingPips ?? false, ref togglesChanged);
            UpdateToggle("magnified_ui", ws?.MagnifiedUi ?? false, ref togglesChanged);
            UpdateToggle("precision_lines", ws?.PrecisionLines ?? false, ref togglesChanged);
            UpdateToggle("turret_light_amplification", frame.Turret?.LightAmplification ?? false, ref togglesChanged);

            if (togglesChanged)
            {
                OnPropertyChanged(nameof(ToggleStates));
            }

            if (infoChanged)
            {
                OnPropertyChanged(nameof(InfoValues));
            }

            if (AutoSwitchEnabled && !IsEditMode)
            {
                var targetTrigger = DetermineProfileTrigger(frame);
                var matching = Profiles.FirstOrDefault(p => p.Trigger == targetTrigger)
                               ?? (frame.Vehicle?.State is not null
                                   ? Profiles.FirstOrDefault(p => p.Trigger == ProfileTrigger.Flight)
                                   : null);

                if (matching is not null && matching != ActiveProfile)
                {
                    ActiveProfile = matching;
                    ProfileChanged?.Invoke();
                }
            }
        });
    }

    private static ProfileTrigger DetermineProfileTrigger(TelemetryStreamResponse frame)
    {
        var state = frame.Actor?.State;

        if (frame.Vehicle?.State is not null)
        {
            if (state?.HasOperatorMode == true)
            {
                return state.OperatorMode switch
                {
                    ActorOperatorMode.Mining => ProfileTrigger.Mining,
                    ActorOperatorMode.Salvage => ProfileTrigger.Salvage,
                    ActorOperatorMode.Scanning => ProfileTrigger.Scanning,
                    ActorOperatorMode.QuantumNavigation => ProfileTrigger.Quantum,
                    ActorOperatorMode.Turret => ProfileTrigger.Turret,
                    ActorOperatorMode.Combat => ProfileTrigger.Combat,
                    _ => ProfileTrigger.Flight
                };
            }

            return ProfileTrigger.Flight;
        }

        if (state?.Locomotion == ActorLocomotionState.Eva)
            return ProfileTrigger.Eva;

        return ProfileTrigger.OnFoot;
    }

    partial void OnActiveProfileChanged(CockpitProfile? value)
    {
        if (value is not null)
        {
            Layout.ActiveProfileId = value.Id;
            LayoutService.Save(Layout);
            ProfileChanged?.Invoke();
        }
    }

    partial void OnAutoSwitchEnabledChanged(bool value)
    {
        Layout.AutoSwitchEnabled = value;
        LayoutService.Save(Layout);
    }

    [RelayCommand]
    private void ToggleEditMode()
    {
        IsEditMode = !IsEditMode;
        if (!IsEditMode)
            LayoutService.Save(Layout);
        ProfileChanged?.Invoke();
    }

    [RelayCommand]
    private void Connect()
    {
        if (string.IsNullOrWhiteSpace(Passphrase))
        {
            ConnectionState = "Bitte erst die Passphrase aus den SC-Optionen eingeben!";
            return;
        }

        var trimmed = Passphrase.Trim();
        _settings.SetPassphrase(trimmed);
        _settings.Save();

        _telemetry.Start(trimmed, _settings.GetServerAddress());
    }

    [RelayCommand]
    private void Disconnect()
    {
        _telemetry.Stop();
        ConnectionState = LocalizationService.Current["Status_Disconnected"];
    }

    [RelayCommand]
    private async Task TestLightsAsync()
    {
        try
        {
            var res = await _telemetry.TriggerActionAsync("v_lights");
            LastActionResult = res is null
                ? LocalizationService.Current["Status_Disconnected"]
                : $"{res.Status} {res.Message}";
        }
        catch (Exception ex)
        {
            LastActionResult = $"Fehler: {ex.Message}";
        }
    }

    public CockpitLayout Layout { get; private set; } = LayoutService.Load();

    public ObservableCollection<CockpitProfile> Profiles { get; } = new();

    [ObservableProperty] private CockpitProfile? _activeProfile;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private bool _autoSwitchEnabled = true;

    [ObservableProperty] private double _shieldPercent;
    [ObservableProperty] private string _shieldPercentText = "0%";
    [ObservableProperty] private double _hullPercent = 100;
    [ObservableProperty] private string _hullPercentText = "100%";

    public event Action? ProfileChanged;

    public void ResetLayoutToDefault()
    {
        var path = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SC-Cockpit",
            "layout.json");

        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);

        Layout = LayoutService.Load();
        LayoutService.Save(Layout);

        Profiles.Clear();
        foreach (var profile in Layout.Profiles)
        {
            Profiles.Add(profile);
        }

        ActiveProfile = Profiles.FirstOrDefault(p => p.Id == Layout.ActiveProfileId)
                        ?? Profiles.FirstOrDefault();
        ProfileChanged?.Invoke();
    }

    public void Dispose() => _telemetry.Dispose();
}