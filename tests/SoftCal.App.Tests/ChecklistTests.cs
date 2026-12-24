using System.IO;
using AwesomeAssertions;
using SoftCal.App.Services;
using SoftCal.Windows.NightLight;
using SoftCal.Windows.OsState;
using Xunit;

namespace SoftCal.App.Tests;

/// <summary>The list before measuring, and what the last page reminds of.</summary>
public sealed class ChecklistTests : IDisposable
{
    private static readonly PowerState Desktop = new(false, false, null, null);

    public ChecklistTests() => Checklist.Forget();

    public void Dispose() => Checklist.Forget();

    [Fact]
    public void What_was_on_before_measuring_is_remembered_for_the_last_page()
    {
        Checklist.States(nightLight: true, colorFilter: false, Desktop, tintingApp: false);
        var after = Checklist.States(nightLight: false, colorFilter: false, Desktop, tintingApp: false);

        after[ChecklistId.NightLight].Should().BeFalse("it is off now");
        Checklist.WasOn(ChecklistId.NightLight).Should().BeTrue();
        Checklist.WasOn(ChecklistId.ColorFilters).Should().BeFalse("it never was");
    }

    [Fact]
    public void Nothing_is_said_of_what_Windows_does_not_tell()
    {
        var states = Checklist.States(nightLight: null, colorFilter: false, Desktop, tintingApp: false);

        states.Keys.Should().BeEquivalentTo([ChecklistId.ColorFilters]);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Automatic_brightness_is_the_setting_for_the_power_in_use(bool onBattery, bool expected)
    {
        var laptop = new PowerState(onBattery, false, AdaptiveBrightnessOnAc: true, AdaptiveBrightnessOnBattery: false);

        Checklist.States(nightLight: false, colorFilter: false, laptop, tintingApp: false)[ChecklistId.AutomaticBrightness].Should().Be(expected);
    }

    [Fact]
    public void Only_what_is_or_was_on_is_shown()
    {
        Checklist.ToShow(Checklist.States(nightLight: false, colorFilter: false, Desktop, tintingApp: false)).Should().BeEmpty();

        Shown(Checklist.States(nightLight: true, colorFilter: false, Desktop, tintingApp: false)).Should().Equal(ChecklistId.NightLight);
        Shown(Checklist.States(nightLight: false, colorFilter: false, Desktop, tintingApp: false)).Should().Equal([ChecklistId.NightLight], "it shows as off now, and is there to turn back on");
    }

    [Fact]
    public void Night_light_is_shown_when_Windows_does_not_tell_of_it()
    {
        Shown(Checklist.States(nightLight: null, colorFilter: false, Desktop, tintingApp: false)).Should().Equal(ChecklistId.NightLight);
    }

    [Fact]
    public void Everything_has_a_line_and_its_buttons_open_Windows_settings()
    {
        Checklist.Items.Select(i => i.Id).Should().BeEquivalentTo(Enum.GetValues<ChecklistId>());
        Checklist.Items.Where(i => i.Settings is not null && i.Id != ChecklistId.Overlay)
            .Should().OnlyContain(i => i.Settings!.Target.StartsWith("ms-settings:", StringComparison.Ordinal));
    }

    [Fact]
    public void The_schedule_the_energy_saver_and_the_overlay_are_shown_while_on()
    {
        var saving = new PowerState(true, true, null, null);

        Shown(Checklist.States(nightLight: false, colorFilter: false, saving, tintingApp: false, schedule: true, overlay: true))
            .Should().Equal(ChecklistId.NightLightSchedule, ChecklistId.EnergySaver, ChecklistId.Overlay);
    }

    /// <summary>Nothing about the whole PC waits until the monitor's page to be told.</summary>
    [Fact]
    public void The_first_page_tells_of_every_finding_that_is_not_about_one_monitor()
    {
        var everything = new PowerState(true, true, true, true);
        foreach (var (active, schedule) in new (bool?, bool?)[] { (true, true), (false, true), (null, null) })
        {
            var findings = WindowsColorStateProbe.Evaluate(
                new NightLightReport([], active, null, schedule, string.Empty), new ColorFilterState(true, null), everything, true, [], ["The NVIDIA overlay"]);

            findings.Where(f => f.Severity != FindingSeverity.Info).Should().OnlyContain(f => Checklist.Covers(f));
        }
    }

    private static IEnumerable<ChecklistId> Shown(IReadOnlyDictionary<ChecklistId, bool> states) => Checklist.ToShow(states).Select(i => i.Id);
}

/// <summary>The log of an error, written while something has already gone wrong.</summary>
public sealed class ErrorLogTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "softcal-tests", Guid.NewGuid().ToString("N"));

    public ErrorLogTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void It_goes_to_the_next_folder_when_the_first_cannot_be_written()
    {
        // A file where the folder should be: it can be neither made nor written into.
        var taken = Path.Combine(_folder, "logs");
        File.WriteAllText(taken, string.Empty);

        var path = AppPaths.WriteErrorLog(new InvalidOperationException("it broke"), [taken, Path.Combine(_folder, "other")]);

        path.Should().StartWith(Path.Combine(_folder, "other"));
        File.ReadAllText(path!).Should().Contain("it broke");
        AppPaths.WriteErrorLog(new InvalidOperationException(), [taken]).Should().BeNull("and it does not fail when none can");
    }
}
