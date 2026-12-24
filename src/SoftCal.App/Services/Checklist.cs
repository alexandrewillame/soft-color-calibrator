using System.Diagnostics;
using SoftCal.Windows.NightLight;
using SoftCal.Windows.OsState;

namespace SoftCal.App.Services;

/// <summary>What Windows, or an app in it, can do to the colors of the screen.</summary>
internal enum ChecklistId
{
    NightLight,
    NightLightSchedule,
    ColorFilters,
    AutomaticBrightness,
    EnergySaver,
    TintingApps,
    Overlay,
}

/// <param name="Why">Why it must be off to measure.</param>
/// <param name="After">What the last page says of turning it back on.</param>
/// <param name="Settings">Where Windows has it (null: not in Windows).</param>
internal sealed record ChecklistItem(ChecklistId Id, string Name, string Why, string After, PreflightAction? Settings = null);

/// <summary>
/// What must be off to measure, and may be turned back on at the end. SoftCal turns nothing on or off here: it shows what
/// Windows tells of it, and opens where to change it. What was seen on is known until SoftCal closes (a language change
/// opens a new window).
/// </summary>
internal static class Checklist
{
    /// <summary>Apps that tint the screen, by process name, with the name the user knows.</summary>
    private static readonly (string Process, string Name)[] Tinting = [("flux", "f.lux"), ("LightBulb", "LightBulb"), ("Iris", "Iris"), ("CareUEyes", "CareUEyes"), ("SunsetScreen", "SunsetScreen")];

    private static readonly HashSet<ChecklistId> SeenOn = [];

    public static IReadOnlyList<ChecklistItem> Items { get; } =
    [
        new(
            ChecklistId.NightLight,
            "Night light",
            "It tints the whole screen.",
            "Turn it on again if you use it, or its schedule: it only tints the screen while it is on.",
            new PreflightAction("Open Night light settings", "ms-settings:nightlight")),
        new(
            ChecklistId.NightLightSchedule,
            "Night light's schedule",
            "It may turn Night light on while measuring.",
            "Turn it on again if you use it.",
            new PreflightAction("Open Night light settings", "ms-settings:nightlight")),
        new(
            ChecklistId.ColorFilters,
            "Color filters",
            "They change every color on the screen (Win+Ctrl+C turns them on and off).",
            "Turn them on again if you use them (Win+Ctrl+C).",
            new PreflightAction("Open Color filters settings", "ms-settings:easeofaccess-colorfilter")),
        new(
            ChecklistId.AutomaticBrightness,
            "Automatic brightness in Windows",
            "Mostly on laptops: the screen then follows the light in the room or the picture shown.",
            "Turn it on again if you use it; the brightness then moves away from the one you have just set.",
            new PreflightAction("Open Display settings", "ms-settings:display")),
        new(
            ChecklistId.EnergySaver,
            "Energy saver",
            "It may dim the screen. Plug in, or turn it off.",
            "Turn it on again if you use it.",
            new PreflightAction("Open Energy saver settings", "ms-settings:batterysaver")),
        new(
            ChecklistId.TintingApps,
            "Apps that tint the screen",
            "Close them to measure, for example f.lux or LightBulb.",
            "Start them again if you use them, for example f.lux or LightBulb."),
        new(
            ChecklistId.Overlay,
            "NVIDIA overlay",
            "It may show a pop-up when measuring starts. To be safe, turn the overlay off in the NVIDIA App.",
            "Turn it on again if you use it.",
            new PreflightAction("Open NVIDIA App", PreflightAction.NvidiaApp)),
    ];

    /// <summary>Whether the first page tells of this finding, which then only comes back later if it stops a
    /// measurement: it is about the whole PC, not about one monitor.</summary>
    public static bool Covers(PreflightFinding finding) => finding.Area is "Night light" or "Color filters" or "Power" or "Overlays";

    /// <summary>What Windows tells now: on (true), off (false), or nothing (missing: not something Windows knows).</summary>
    public static IReadOnlyDictionary<ChecklistId, bool> ReadStates()
    {
        var nightLight = NightLightReader.Read();
        return States(
            nightLight.Active,
            OsProbes.ReadColorFilters().Active,
            OsProbes.ReadPower(),
            TintingApps().Count > 0,
            nightLight.ScheduleEnabled == true,
            OsProbes.ReadOverlays().Count > 0);
    }

    /// <summary>The states from what was read; notes what is on, to turn back on at the end.</summary>
    internal static IReadOnlyDictionary<ChecklistId, bool> States(bool? nightLight, bool colorFilter, PowerState power, bool tintingApp, bool schedule = false, bool overlay = false)
    {
        var states = new Dictionary<ChecklistId, bool>
        {
            [ChecklistId.ColorFilters] = colorFilter,
        };
        if (nightLight is { } night)
        {
            states[ChecklistId.NightLight] = night;
        }

        // Only a PC with a light sensor has the setting.
        if ((power.OnBattery == true ? power.AdaptiveBrightnessOnBattery : power.AdaptiveBrightnessOnAc) is { } adaptive)
        {
            states[ChecklistId.AutomaticBrightness] = adaptive;
        }

        // Told only when on: most PCs have none of these, and none of the known apps running does not mean there is none.
        foreach (var (id, on) in new[]
        {
            (ChecklistId.NightLightSchedule, schedule),
            (ChecklistId.EnergySaver, power.EnergySaverOn == true),
            (ChecklistId.TintingApps, tintingApp),
            (ChecklistId.Overlay, overlay),
        })
        {
            if (on)
            {
                states[id] = true;
            }
        }

        SeenOn.UnionWith(states.Where(s => s.Value).Select(s => s.Key));
        return states;
    }

    /// <summary>Whether it was on at some point since SoftCal started.</summary>
    public static bool WasOn(ChecklistId id) => SeenOn.Contains(id);

    /// <summary>What there is to show: what is or was on, and Night light when Windows does not tell. The rest needs
    /// nothing from the user.</summary>
    public static IReadOnlyList<ChecklistItem> ToShow(IReadOnlyDictionary<ChecklistId, bool> states) =>
        [.. Items.Where(i => WasOn(i.Id) || (i.Id == ChecklistId.NightLight && !states.ContainsKey(i.Id)))];

    /// <summary>The apps running now that tint the screen.</summary>
    public static IReadOnlyList<string> TintingApps()
    {
        var running = new List<string>();
        foreach (var (process, name) in Tinting)
        {
            var found = Process.GetProcessesByName(process);
            if (found.Length > 0)
            {
                running.Add(name);
            }

            foreach (var p in found)
            {
                p.Dispose();
            }
        }

        return running;
    }

    /// <summary>For tests: as at the start.</summary>
    internal static void Forget() => SeenOn.Clear();
}
