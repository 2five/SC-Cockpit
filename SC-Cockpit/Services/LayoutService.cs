using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using SC_Cockpit.Models;

namespace SC_Cockpit.Services;

public static class LayoutService
{
    private static readonly string LayoutPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SC-Cockpit",
        "layout.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static CockpitLayout Load()
    {
        try
        {
            if (File.Exists(LayoutPath))
            {
                var json = File.ReadAllText(LayoutPath);
                var layout = JsonSerializer.Deserialize<CockpitLayout>(json, JsonOptions);
                if (layout is not null && layout.Profiles.Count > 0)
                    return layout;
            }
        }
        catch
        {
            // Fallback auf Default-Layout
        }

        var defaultLayout = CreateDefaultLayout();
        Save(defaultLayout);
        return defaultLayout;
    }

    public static void Save(CockpitLayout layout)
    {
        var dir = Path.GetDirectoryName(LayoutPath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(layout, JsonOptions);
        File.WriteAllText(LayoutPath, json);
    }

    public static CockpitLayout CreateDefaultLayout()
    {
        var onFoot = new CockpitProfile
        {
            Name = "On-Foot",
            Trigger = ProfileTrigger.OnFoot,
            Columns = 6,
            Rows = 5,
            Widgets = new List<WidgetItem>
            {
                // Gruppe: ENVIRONMENT (Col 0..1, Row 0..1)
                new() { Type = WidgetType.GroupFrame, Title = "ENVIRONMENT", Col = 0, Row = 0, ColSpan = 2, RowSpan = 2, AccentColor = "#30363D" },
                new() { Type = WidgetType.InfoReadout, Title = "EXTERNAL TEMP", TelemetryKey = "external_temp", Col = 0, Row = 0, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.InfoReadout, Title = "GRAVITY", TelemetryKey = "gravity", Col = 1, Row = 0, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.InfoReadout, Title = "PRESSURE", TelemetryKey = "pressure", Col = 0, Row = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.InfoReadout, Title = "RADIATION RATE", TelemetryKey = "radiation_rate", Col = 1, Row = 1, AccentColor = "#58A6FF" },

                // Gruppe: STATS (Col 4..5, Row 0)
                new() { Type = WidgetType.GroupFrame, Title = "STATS", Col = 4, Row = 0, ColSpan = 2, RowSpan = 1, AccentColor = "#30363D" },
                new() { Type = WidgetType.InfoReadout, Title = "CLIENT FPS", TelemetryKey = "client_fps", Col = 4, Row = 0, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.InfoReadout, Title = "SERVER FPS", TelemetryKey = "server_fps", Col = 5, Row = 0, AccentColor = "#58A6FF" },

                // Gruppe: COMMANDS (Col 4..5, Row 1)
                new() { Type = WidgetType.GroupFrame, Title = "COMMANDS", Col = 4, Row = 1, ColSpan = 2, RowSpan = 1, AccentColor = "#30363D" },
                new() { Type = WidgetType.ActionButton, Title = "Light", ActionName = "toggle_flashlight", Col = 4, Row = 1, AccentColor = "#D29922" },
                new() { Type = WidgetType.ActionButton, Title = "Helmet", ActionName = "toggleEquipHelmet", Col = 5, Row = 1, AccentColor = "#3FB950" },

                // Mittlere Reihe: Vitals (Row 2)
                new() { Type = WidgetType.BodyTempTile, Title = "Temp", Col = 1, Row = 2, AccentColor = "#E6EDF3" },
                new() { Type = WidgetType.ThirstGauge, Title = "Thirst", Col = 2, Row = 2, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.HungerGauge, Title = "Hunger", Col = 3, Row = 2, AccentColor = "#FF7A45" },
                new() { Type = WidgetType.HeartRateTile, Title = "Puls", Col = 4, Row = 2, AccentColor = "#E6EDF3" },

                // Untere Reihe: Große Gauges (Row 3..4)
                new() { Type = WidgetType.OxygenGauge, Title = "O₂", Col = 0, Row = 3, ColSpan = 2, RowSpan = 2, AccentColor = "#6B8CFF" },
                new() { Type = WidgetType.HealthGauge, Title = "HP", Col = 2, Row = 3, ColSpan = 2, RowSpan = 2, AccentColor = "#FF5F5F" },
                new() { Type = WidgetType.IntoxGauge, Title = "Med", Col = 4, Row = 3, ColSpan = 2, RowSpan = 2, AccentColor = "#FF7A45" }
            }
        };

        var flight = new CockpitProfile
        {
            Name = "Cockpit / Flight",
            Trigger = ProfileTrigger.Flight,
            Columns = 7,
            Rows = 5,
            Widgets = new List<WidgetItem>
            {
                // Gruppe: FLIGHT & SYSTEMS (Col 0..3, Row 0..1)
                new() { Type = WidgetType.GroupFrame, Title = "FLIGHT & SYSTEMS", Col = 0, Row = 0, ColSpan = 4, RowSpan = 2, AccentColor = "#30363D" },
                new() { Type = WidgetType.ActionButton, Title = "Flight Ready", ActionName = "v_flightready", Col = 0, Row = 0, AccentColor = "#238636" },
                new() { Type = WidgetType.ActionToggle, Title = "Toggle Power", ActionName = "v_power_toggle", TelemetryKey = "powerplants", Col = 1, Row = 0, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionToggle, Title = "Toggle Engines", ActionName = "v_power_toggle_thrusters", TelemetryKey = "engines", Col = 2, Row = 0, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionToggle, Title = "Toggle Shields", ActionName = "v_power_toggle_shields", TelemetryKey = "shield_generators", Col = 3, Row = 0, AccentColor = "#58A6FF" },

                new() { Type = WidgetType.ActionToggle, Title = "Doors", ActionName = "v_toggle_all_doors", TelemetryKey = "doors_open", Col = 0, Row = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionToggle, Title = "Gear", ActionName = "v_toggle_landing_system", TelemetryKey = "gear", Col = 1, Row = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionToggle, Title = "VTOL", ActionName = "v_vtol_toggle", TelemetryKey = "vtol", Col = 2, Row = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionToggle, Title = "Coupled", ActionName = "v_ifcs_vector_decoupling_toggle", TelemetryKey = "coupled", Col = 3, Row = 1, AccentColor = "#58A6FF" },

                // Rechts oben: Performance, Speed & Funk (Col 4..6, Row 0..1)
                new() { Type = WidgetType.InfoReadout, Title = "CLIENT FPS", TelemetryKey = "client_fps", Col = 4, Row = 0, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.SpeedReadout, Title = "SPEED", Col = 5, Row = 0, ColSpan = 2, RowSpan = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.InfoReadout, Title = "SERVER FPS", TelemetryKey = "server_fps", Col = 4, Row = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionButton, Title = "Radar Ping", ActionName = "v_invoke_ping", Col = 5, Row = 1, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionButton, Title = "Hail Target", ActionName = "v_target_hail", Col = 6, Row = 1, AccentColor = "#58A6FF" },

                // Mitte: Licht, Gauges, Status & ATC (Col 0..6, Row 2..3)
                new() { Type = WidgetType.ActionToggle, Title = "Lights", ActionName = "v_lights", TelemetryKey = "lights", Col = 0, Row = 2, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ActionToggle, Title = "Night Vision", ActionName = "v_light_amplification_toggle", TelemetryKey = "flight_light_amplification", Col = 0, Row = 3, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.ShieldsGauge, Title = "SHD", Col = 1, Row = 2, ColSpan = 2, RowSpan = 2, AccentColor = "#6B8CFF" },
                new() { Type = WidgetType.StatusIndicator, Title = "LANDED", TelemetryKey = "is_landed", Col = 3, Row = 2, AccentColor = "#3FB950" },
                new() { Type = WidgetType.HullGauge, Title = "HULL", Col = 4, Row = 2, ColSpan = 2, RowSpan = 2, AccentColor = "#3FB950" },
                new() { Type = WidgetType.ActionButton, Title = "ATC Landing", ActionName = "v_atc_request", Col = 6, Row = 2, AccentColor = "#E3B341" },
                new() { Type = WidgetType.ActionButton, Title = "ATC Cargo", ActionName = "v_atc_loading_area_request", Col = 6, Row = 3, AccentColor = "#E3B341" },

                // Untere Leiste (Row 4)
                new() { Type = WidgetType.InfoReadout, Title = "EXTERNAL TEMP", TelemetryKey = "external_temp", Col = 0, Row = 4, AccentColor = "#58A6FF" },
                new() { Type = WidgetType.HoldConfirmButton, Title = "Self Destruct", ActionName = "v_self_destruct", Col = 1, Row = 4, HoldDurationMs = 1500, AccentColor = "#F85149" },
                new() { Type = WidgetType.AnnunciatorPanel, Title = "ANNUNCIATORS", Col = 2, Row = 4, ColSpan = 3, RowSpan = 1, AccentColor = "#30363D" },
                new() { Type = WidgetType.HoldConfirmButton, Title = "EJECT", ActionName = "v_eject", Col = 5, Row = 4, HoldDurationMs = 1500, AccentColor = "#F85149" },
                new() { Type = WidgetType.ActionButton, Title = "Request Docking", ActionName = "v_atc_docking_request", Col = 6, Row = 4, AccentColor = "#E3B341" }
            }
        };

        return new CockpitLayout
        {
            AutoSwitchEnabled = true,
            ActiveProfileId = onFoot.Id,
            Profiles = new List<CockpitProfile> { onFoot, flight }
        };
    }
}