using System.Collections.Generic;
using System.Linq;
using SC_Cockpit.Services;

namespace SC_Cockpit.Models;

public record TelemetryToggleDefinition(string Key, string CategoryKey, string LabelKey)
{
    public string Category => LocalizationService.Current[CategoryKey];
    public string Label => LocalizationService.Current[LabelKey];
}

public static class TelemetryToggleCatalog
{
    public static readonly IReadOnlyList<TelemetryToggleDefinition> All = new List<TelemetryToggleDefinition>
    {
        // Fahrzeug & Türen
        new("lights",       "ToggleCat_Vehicle", "Toggle_lights"),
        new("doors_open",   "ToggleCat_Vehicle", "Toggle_doors_open"),
        new("doors_locked", "ToggleCat_Vehicle", "Toggle_doors_locked"),

        // Flugzustand
        new("gear",           "ToggleCat_Flight", "Toggle_gear"),
        new("vtol",           "ToggleCat_Flight", "Toggle_vtol"),
        new("is_landed",      "ToggleCat_Flight", "Toggle_is_landed"),
        new("transformation", "ToggleCat_Flight", "Toggle_transformation"),
        new("boost_engaged",  "ToggleCat_Flight", "Toggle_boost_engaged"),
        new("boost_critical", "ToggleCat_Flight", "Toggle_boost_critical"),

        // Energie / Power
        new("powerplants",        "ToggleCat_Power", "Toggle_powerplants"),
        new("engines",            "ToggleCat_Power", "Toggle_engines"),
        new("weapons",            "ToggleCat_Power", "Toggle_weapons"),
        new("coolers",            "ToggleCat_Power", "Toggle_coolers"),
        new("life_support",       "ToggleCat_Power", "Toggle_life_support"),
        new("gravity_generators", "ToggleCat_Power", "Toggle_gravity_generators"),
        new("sensors",            "ToggleCat_Power", "Toggle_sensors"),
        new("shield_generators",  "ToggleCat_Power", "Toggle_shield_generators"),
        new("shield_emitters",    "ToggleCat_Power", "Toggle_shield_emitters"),

        // IFCS / Flugsysteme
        new("coupled",                       "ToggleCat_Ifcs", "Toggle_coupled"),
        new("ifcs_esp",                      "ToggleCat_Ifcs", "Toggle_ifcs_esp"),
        new("ifcs_gravity_compensation",     "ToggleCat_Ifcs", "Toggle_ifcs_gravity_compensation"),
        new("ifcs_g_safe",                   "ToggleCat_Ifcs", "Toggle_ifcs_g_safe"),
        new("ifcs_cruise_mode",              "ToggleCat_Ifcs", "Toggle_ifcs_cruise_mode"),
        new("ifcs_speed_limiter",            "ToggleCat_Ifcs", "Toggle_ifcs_speed_limiter"),
        new("ifcs_proximity_assist",         "ToggleCat_Ifcs", "Toggle_ifcs_proximity_assist"),
        new("ifcs_proximity_assist_landing", "ToggleCat_Ifcs", "Toggle_ifcs_proximity_assist_landing"),
        new("ifcs_stability",                "ToggleCat_Ifcs", "Toggle_ifcs_stability"),
        new("ifcs_core",                     "ToggleCat_Ifcs", "Toggle_ifcs_core"),
        new("ifcs_wind_compensation",        "ToggleCat_Ifcs", "Toggle_ifcs_wind_compensation"),
        new("ifcs_command_behaviour",        "ToggleCat_Ifcs", "Toggle_ifcs_command_behaviour"),
        new("ifcs_spacebreak_enables_boost", "ToggleCat_Ifcs", "Toggle_ifcs_spacebreak_enables_boost"),
        new("ifcs_g_safe_disabled_by_boost", "ToggleCat_Ifcs", "Toggle_ifcs_g_safe_disabled_by_boost"),
        new("flight_light_amplification",    "ToggleCat_Ifcs", "Toggle_flight_light_amplification"),

        // Master Mode
        new("mm_scm",     "ToggleCat_MasterMode", "Toggle_mm_scm"),
        new("mm_nav",     "ToggleCat_MasterMode", "Toggle_mm_nav"),
        new("mm_stealth", "ToggleCat_MasterMode", "Toggle_mm_stealth"),
        new("mm_spooled", "ToggleCat_MasterMode", "Toggle_mm_spooled"),

        // Waffen & Turret
        new("staggered_fire",             "ToggleCat_Weapons", "Toggle_staggered_fire"),
        new("gimbals_locked",             "ToggleCat_Weapons", "Toggle_gimbals_locked"),
        new("use_lag_pips",               "ToggleCat_Weapons", "Toggle_use_lag_pips"),
        new("use_single_pips",            "ToggleCat_Weapons", "Toggle_use_single_pips"),
        new("use_fading_pips",            "ToggleCat_Weapons", "Toggle_use_fading_pips"),
        new("magnified_ui",               "ToggleCat_Weapons", "Toggle_magnified_ui"),
        new("precision_lines",            "ToggleCat_Weapons", "Toggle_precision_lines"),
        new("turret_light_amplification", "ToggleCat_Weapons", "Toggle_turret_light_amplification")
    };

    public static TelemetryToggleDefinition? Find(string? key)
        => All.FirstOrDefault(x => x.Key == key);
}