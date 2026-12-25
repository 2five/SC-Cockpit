using System.Collections.Generic;
using System.Linq;
using SC_Cockpit.Services;

namespace SC_Cockpit.Models;

public record TelemetryInfoDefinition(string Key, string CategoryKey, string LabelKey, string Unit = "")
{
    public string Category => LocalizationService.Current[CategoryKey];
    public string Label => LocalizationService.Current[LabelKey];
}

public static class TelemetryInfoCatalog
{
    public static readonly IReadOnlyList<TelemetryInfoDefinition> All = new List<TelemetryInfoDefinition>
    {
        // Performance & Server
        new("client_fps", "InfoCat_Perf", "Info_client_fps", "FPS"),
        new("server_fps", "InfoCat_Perf", "Info_server_fps", "FPS"),

        // Quantum & Navigation
        new("quantum_eta",      "InfoCat_Nav", "Info_quantum_eta", "s"),
        new("quantum_distance", "InfoCat_Nav", "Info_quantum_distance", "km"),
        new("altitude",         "InfoCat_Nav", "Info_altitude", "m"),
        new("radar_altitude",   "InfoCat_Nav", "Info_radar_altitude", "m"),
        new("heading",          "InfoCat_Nav", "Info_heading", "°"),
        new("vsi",              "InfoCat_Nav", "Info_vsi", "m/s"),

        // Umgebung & Actor
        new("gravity",        "InfoCat_Env", "Info_gravity", "G"),
        new("pressure",       "InfoCat_Env", "Info_pressure", "atm"),
        new("external_temp",  "InfoCat_Env", "Info_external_temp", "°C"),
        new("radiation_rate", "InfoCat_Env", "Info_radiation_rate", "µSv/h"),

        // Schiff / Flug
        new("g_force",      "InfoCat_Ship", "Info_g_force", "G"),
        new("speed",        "InfoCat_Ship", "Info_speed", "m/s"),
        new("atmo_density", "InfoCat_Ship", "Info_atmo_density", "kg/m³")
    };

    public static TelemetryInfoDefinition? Find(string? key)
        => All.FirstOrDefault(x => x.Key == key);
}