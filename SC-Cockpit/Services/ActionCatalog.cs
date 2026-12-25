using System.Collections.Generic;
using Sc.Game.Telemetry.V1;

namespace SC_Cockpit.Services;

public record ActionOption(
    string ActionName,
    string CategoryKey,
    string CategoryLabel,
    string DisplayName,
    bool Holdable)
{
    public string FullLabel => $"{DisplayName}  ({ActionName})";
    public override string ToString() => FullLabel;
}

public static class ActionCatalog
{
    // Kategorie-Namen übersetzen (Unbekannte bleiben einfach unverändert)
    private static readonly Dictionary<string, string> CategoryNames = new()
    {
        ["lights_controller"] = "Beleuchtung",
        ["player"] = "Spieler (Zu Fuß)",
        ["player_choice"] = "Spieler (Menüs)",
        ["player_emotes"] = "Emotes",
        ["player_input_optical_tracking"] = "Tracking / FOIP / VR",
        ["seat_general"] = "Cockpit & Türen",
        ["spaceship_docking"] = "Docking",
        ["spaceship_general"] = "Schiff (Allgemein)",
        ["spaceship_mining"] = "Mining",
        ["spaceship_movement"] = "Flug & Landung",
        ["spaceship_power"] = "Energie (Power)",
        ["spaceship_quantum"] = "Quantum Travel",
        ["spaceship_radar"] = "Radar",
        ["spaceship_salvage"] = "Salvage",
        ["spaceship_scanning"] = "Scanning",
        ["spaceship_target_hailing"] = "Kommunikation",
        ["spaceship_weapons"] = "Waffen"
    };

    // Bekannte Action-IDs übersetzen (Unbekannte bleiben einfach unverändert)
    private static readonly Dictionary<string, string> ActionNames = new()
    {
        // Beleuchtung
        ["v_lights"] = "Licht umschalten",
        ["v_lights_on"] = "Licht AN",
        ["v_lights_off"] = "Licht AUS",

        // Spieler
        ["mobiglas"] = "MobiGlas",
        ["v_starmap"] = "Starmap",
        ["pc_pit_inventory"] = "Inventar",
        ["toggle_flashlight"] = "Taschenlampe",
        ["toggleEquipHelmet"] = "Helm auf/ab",
        ["visor_wipe"] = "Visier wischen",

        // Cockpit & Türen
        ["v_open_all_doors"] = "Alle Türen öffnen",
        ["v_close_all_doors"] = "Alle Türen schließen",
        ["v_toggle_all_doors"] = "Türen umschalten",
        ["v_lock_all_doors"] = "Türen verriegeln",
        ["v_unlock_all_doors"] = "Türen entriegeln",
        ["v_toggle_all_doorlocks"] = "Türschlösser umschalten",
        ["v_lock_all_ports"] = "Ports verriegeln",
        ["v_unlock_all_ports"] = "Ports entriegeln",
        ["v_toggle_all_portlocks"] = "Port-Schlösser umschalten",
        ["v_light_amplification_toggle"] = "Nachtsicht umschalten",
        ["v_light_amplification_on"] = "Nachtsicht AN",
        ["v_light_amplification_off"] = "Nachtsicht AUS",
        ["v_eject"] = "Schleudersitz (EJECT)",
        ["v_emergency_exit"] = "Notausstieg",

        // Operator Modes
        ["v_set_flight_mode"] = "Modus: Flug",
        ["v_set_guns_mode"] = "Modus: Waffen",
        ["v_set_mining_mode"] = "Modus: Mining",
        ["v_set_quantum_mode"] = "Modus: Quantum",
        ["v_set_refuel_mode"] = "Modus: Tanken",
        ["v_set_salvage_mode"] = "Modus: Salvage",
        ["v_set_scan_mode"] = "Modus: Scan",

        // Schiff allgemein & Docking
        ["v_flightready"] = "Flight Ready",
        ["v_self_destruct"] = "Selbstzerstörung",
        ["v_toggle_docking_request"] = "Docking anfragen",
        ["v_atc_request"] = "ATC Landeerlaubnis",
        ["v_atc_loading_area_request"] = "ATC Ladezone",
        ["v_target_hail"] = "Ziel anfunken",

        // Flug & Landung
        ["v_toggle_landing_system"] = "Fahrwerk umschalten",
        ["v_deploy_landing_system"] = "Fahrwerk ausfahren",
        ["v_retract_landing_system"] = "Fahrwerk einfahren",
        ["v_vtol_toggle"] = "VTOL umschalten",
        ["v_vtol_on"] = "VTOL AN",
        ["v_vtol_off"] = "VTOL AUS",
        ["v_master_mode_cycle"] = "Master Mode wechseln",
        ["v_master_mode_set_scm"] = "Master Mode: SCM",
        ["v_master_mode_set_nav"] = "Master Mode: NAV",
        ["v_ifcs_vector_decoupling_toggle"] = "Coupled / Decoupled",
        ["v_ifcs_toggle_gforce_safety"] = "G-Safe umschalten",
        ["v_ifcs_toggle_esp"] = "ESP umschalten",
        ["v_ifcs_proximity_assist_toggle"] = "Proximity Assist",
        ["v_ifcs_speed_limiter_toggle"] = "Speed Limiter",
        ["v_ifcs_gravity_compensation_toggle"] = "Schwerkraft-Ausgleich",
        ["v_ifcs_wind_compensation_toggle"] = "Wind-Ausgleich",
        ["v_ifcs_reset_gmeter_max"] = "G-Meter Peak reset",

        // Energie (Power)
        ["v_power_toggle"] = "Strom umschalten",
        ["v_power_set_on"] = "Strom AN",
        ["v_power_set_off"] = "Strom AUS",
        ["v_power_toggle_shields"] = "Schilde umschalten",
        ["v_power_toggle_thrusters"] = "Triebwerke umschalten",
        ["v_power_toggle_weapons"] = "Waffen umschalten",

        // Quantum, Radar & Scan
        ["v_toggle_qdrive_engagement"] = "Quantum-Sprung",
        ["v_invoke_ping"] = "Radar-Ping",
        ["v_scanning_trigger_scan"] = "Scan starten",

        // Mining & Salvage
        ["v_jettison_volatile_cargo"] = "Instabile Fracht abwerfen",
        ["v_mining_use_consumable1"] = "Mining Consumable 1",
        ["v_mining_use_consumable2"] = "Mining Consumable 2",
        ["v_mining_use_consumable3"] = "Mining Consumable 3",
        ["v_salvage_focus_fracture"] = "Salvage: Fracture",
        ["v_salvage_focus_disintegrate"] = "Salvage: Disintegrate"
    };

    public static string GetCategoryLabel(string category)
        => CategoryNames.TryGetValue(category, out var label) ? label : category;

    public static string GetActionLabel(string actionName)
        => ActionNames.TryGetValue(actionName, out var label) ? label : actionName;

    public static ActionOption FromProto(TriggerableAction action)
        => new(
            action.ActionName,
            action.Category,
            GetCategoryLabel(action.Category),
            GetActionLabel(action.ActionName),
            action.Holdable);
}