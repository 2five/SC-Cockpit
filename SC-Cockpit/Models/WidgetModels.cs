using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SC_Cockpit.Models;

/// <summary>
/// Wann ein Profil automatisch aktiviert werden soll (Auto-Switch).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProfileTrigger
{
    Manual,        // Nur manuell wählbar
    OnFoot,        // actor.state.locomotion == OnFoot
    Eva,           // actor.state.locomotion == Eva
    Flight,        // Seated + Fahrzeug, kein spezieller Mode (Standard-Cockpit)
    Combat,        // operator_mode == Combat
    Quantum,       // operator_mode == QuantumNavigation
    Mining,        // operator_mode == Mining
    Salvage,       // operator_mode == Salvage
    Scanning,      // operator_mode == Scanning
    Turret         // operator_mode == Turret / crew_role == Gunner
}

/// <summary>
/// Art des Widgets auf dem Board.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WidgetType
{
    // Struktur
    GroupFrame,       // Rahmen mit Titel, liegt auf Ebene 0 hinter den Widgets

    // Klickbare Actions
    ActionButton,     // Normaler Button (z. B. ATC, Flight Ready, MobiGlas)
    ActionToggle,     // Button mit Live-Status-Farbe (z. B. Gear, VTOL, Doors, Lights, Power)
    HoldConfirmButton,// Aufladender Kreis-Button für gefährliche Actions (v_eject, v_self_destruct)
    InfoReadout,       // <-- NEU: universelles Zahlen-/Text-Widget
    StatusIndicator,   // NEU: Reines Status-Lämpchen ohne Klick-Aktion

    // Vitals (wie deine In-Game-Leiste)
    HealthGauge,
    OxygenGauge,
    HungerGauge,      // NEU: Sättigung
    ThirstGauge,      // NEU: Durst
    BodyTempTile,
    HeartRateTile,
    IntoxGauge,

    // Flug- & Schiffsanzeigen
    SpeedReadout,
    FuelReadout,
    ShieldsGauge,
    HullGauge,
    AnnunciatorPanel,
}

public class WidgetItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public WidgetType Type { get; set; } = WidgetType.ActionButton;
    public string Title { get; set; } = "Widget";

    // Optionale Verknüpfung zur SC-API
    public string? ActionName { get; set; }
    public string? TelemetryKey { get; set; }

    // Position & Größe im Grid (1..4)
    public int Col { get; set; }
    public int Row { get; set; }
    public int ColSpan { get; set; } = 1;
    public int RowSpan { get; set; } = 1;

    // Optik & Sicherheit
    public string AccentColor { get; set; } = "#58A6FF";
    public int HoldDurationMs { get; set; } = 1500; // Für HoldConfirmButton oder Holdable Actions
}

public class CockpitProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Standard";
    public ProfileTrigger Trigger { get; set; } = ProfileTrigger.Manual;

    // Grid-Größe pro Profil einstellbar (oder global als Standard)
    public int Columns { get; set; } = 6;
    public int Rows { get; set; } = 4;

    public List<WidgetItem> Widgets { get; set; } = new();
}

public class CockpitLayout
{
    public bool AutoSwitchEnabled { get; set; } = true;
    public string? ActiveProfileId { get; set; }
    public List<CockpitProfile> Profiles { get; set; } = new();
}