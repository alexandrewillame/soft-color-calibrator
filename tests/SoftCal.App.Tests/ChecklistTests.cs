using System.IO;
using AwesomeAssertions;
using SoftCal.App.Services;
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
    public void Everything_that_can_be_turned_off_is_on_the_last_page_too()
    {
        Checklist.Items.Select(i => i.Id).Should().OnlyHaveUniqueItems().And.HaveCount(Enum.GetValues<ChecklistId>().Length);
        Checklist.Items.Where(i => i.After is null).Select(i => i.Id).Should().BeEquivalentTo([ChecklistId.WarmUp, ChecklistId.RoomLight]);
        Checklist.Items.Where(i => i.Settings is not null).Should().OnlyContain(i => i.Settings!.Target.StartsWith("ms-settings:", StringComparison.Ordinal));
    }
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
