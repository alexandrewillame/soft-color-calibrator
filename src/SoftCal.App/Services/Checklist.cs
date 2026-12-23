using System.Diagnostics;
using SoftCal.Windows.NightLight;
using SoftCal.Windows.OsState;

namespace SoftCal.App.Services;

/// <summary>The lines of the checklists: what to do before measuring, and what to put back afterwards.</summary>
internal enum ChecklistId
{
    WarmUp,
    PictureModes,
    NightLight,
    ColorFilters,
    AutomaticBrightness,
    TintingApps,
    RoomLight,
}

/// <summary>One thing to see to before measuring and, when it is something to put back, what the last page says of it.</summary>
/// <param name="Settings">Where Windows has it (null: not in Windows).</param>
internal sealed record ChecklistItem(ChecklistId Id, string Before, string BeforeHow, string? After = null, string? AfterHow = null, PreflightAction? Settings = null);

/// <summary>
/// The checklist before measuring, and the same things again at the end, to be put back. SoftCal turns nothing on or off
/// here: it says what, shows what Windows tells of it, and opens where to change it. What was seen on, and what the user
/// ticked, lasts until SoftCal closes (a language change opens a new window).
/// </summary>
internal static class Checklist
{
    /// <summary>Apps that tint the screen, by process name, with the name the user knows.</summary>
    private static readonly (string Process, string Name)[] Tinting = [("flux", "f.lux"), ("LightBulb", "LightBulb"), ("Iris", "Iris"), ("CareUEyes", "CareUEyes"), ("SunsetScreen", "SunsetScreen")];

    private static readonly HashSet<ChecklistId> SeenOn = [];

    public static IReadOnlyList<ChecklistItem> Items { get; } =
    [
        new(
            ChecklistId.WarmUp,
            "The monitor has been on for 30 minutes",
            "Its brightness and colors settle while it warms up."),
        new(
            ChecklistId.PictureModes,
            "Turn off the monitor's automatic picture modes",
            "In the monitor's own menu: dynamic contrast, ECO or power saving, eye care or low blue light, automatic brightness.",
            "The monitor's automatic picture modes",
            "Best left off: they change the picture you have just adjusted. Turn on only what you miss, in the monitor's own menu."),
        new(
            ChecklistId.NightLight,
            "Turn off Night light",
            "It tints the whole screen.",
            "Night light",
            "Turn it on again if you use it, or its schedule: it only tints the screen while it is on.",
            new PreflightAction("Open Night light settings", "ms-settings:nightlight")),
        new(
            ChecklistId.ColorFilters,
            "Turn off color filters",
            "They change every color on the screen (Win+Ctrl+C turns them on and off).",
            "Color filters",
            "Turn them on again if you use them (Win+Ctrl+C).",
            new PreflightAction("Open Color filters settings", "ms-settings:easeofaccess-colorfilter")),
        new(
            ChecklistId.AutomaticBrightness,
            "Turn off automatic brightness in Windows",
            "Mostly on laptops: the screen then follows the light in the room or the picture shown.",
            "Automatic brightness in Windows",
            "Turn it on again if you use it; the brightness then moves away from the one you have just set.",
            new PreflightAction("Open Display settings", "ms-settings:display")),
        new(
            ChecklistId.TintingApps,
            "Close apps that tint the screen",
            "For example f.lux or LightBulb.",
            "Apps that tint the screen",
            "Start them again if you use them, for example f.lux or LightBulb."),
        new(
            ChecklistId.RoomLight,
            "Keep the light in the room steady",
            "A dim room is best. Leave lamps and curtains as they are until the end."),
    ];

    /// <summary>What the user ticked.</summary>
    public static HashSet<ChecklistId> Ticked { get; } = [];

    /// <summary>What Windows tells now: on (true), off (false), or nothing (missing: not something Windows knows).</summary>
    public static IReadOnlyDictionary<ChecklistId, bool> ReadStates()
    {
        var power = OsProbes.ReadPower();
        return States(NightLightReader.Read().Active, OsProbes.ReadColorFilters().Active, power, TintingApps().Count > 0);
    }

    /// <summary>The states from what was read; notes what is on, for the last page.</summary>
    internal static IReadOnlyDictionary<ChecklistId, bool> States(bool? nightLight, bool colorFilter, PowerState power, bool tintingApp)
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

        // None of the known ones running does not mean there is none.
        if (tintingApp)
        {
            states[ChecklistId.TintingApps] = true;
        }

        SeenOn.UnionWith(states.Where(s => s.Value).Select(s => s.Key));
        return states;
    }

    /// <summary>Whether it was on at some point since SoftCal started: the last page says so first.</summary>
    public static bool WasOn(ChecklistId id) => SeenOn.Contains(id);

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
    internal static void Forget()
    {
        SeenOn.Clear();
        Ticked.Clear();
    }
}
