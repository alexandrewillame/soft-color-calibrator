using AwesomeAssertions;
using SoftCal.Windows.ColorManagement;
using SoftCal.Windows.Safety;
using Xunit;

namespace SoftCal.Windows.Tests;

/// <summary>A hardware calibration taken off while measuring always comes back.</summary>
public sealed class DefaultProfileTests : IDisposable
{
    private const string File = "SoftCal Desk.icc";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "softcal-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void The_profile_is_off_while_measuring_and_back_afterwards()
    {
        var device = new FakeDevice { Name = File };
        var journal = new StateJournal(_directory);

        var guard = DefaultProfileGuard.TakeOff(device, File, journal);
        device.Name.Should().BeNull();
        journal.Pending(DefaultProfileGuard.JournalKind).Should().ContainSingle();

        guard.Restore().Outcome.Should().Be(RestoreOutcome.Restored);
        device.Name.Should().Be(File);
        journal.Pending().Should().BeEmpty();
    }

    [Fact]
    public void After_a_crash_the_restorer_puts_it_back_once_the_display_is_there()
    {
        var device = new FakeDevice { Name = File };
        var journal = new StateJournal(_directory);
        DefaultProfileGuard.TakeOff(device, File, journal);

        // The process dies here: no Restore.
        var entry = journal.Pending().Single();
        new DefaultProfileRestorer(_ => null).Restore(entry).Outcome.Should().Be(RestoreOutcome.Deferred);
        new DefaultProfileRestorer(_ => device).Restore(entry).Outcome.Should().Be(RestoreOutcome.Restored);
        device.Name.Should().Be(File);
    }

    [Fact]
    public void A_profile_Windows_will_not_take_back_stays_journaled()
    {
        var device = new FakeDevice { Name = File };
        var journal = new StateJournal(_directory);
        var guard = DefaultProfileGuard.TakeOff(device, File, journal);
        device.Refuse = true;

        guard.Restore().Outcome.Should().Be(RestoreOutcome.Failed);
        journal.Pending().Should().ContainSingle();
    }

    [Fact]
    public void A_refusal_to_take_it_off_leaves_nothing_behind()
    {
        var device = new FakeDevice { Name = File, Refuse = true };
        var journal = new StateJournal(_directory);

        FluentActions.Invoking(() => DefaultProfileGuard.TakeOff(device, File, journal)).Should().Throw<UnauthorizedAccessException>();

        device.Name.Should().Be(File);
        journal.Pending().Should().BeEmpty();
    }

    [Theory]
    [InlineData(0.2, 350, 0.2, 350)]
    [InlineData(0, 0, 0.25, 250)]
    [InlineData(double.NaN, 350, 0.25, 250)]
    public void A_display_that_does_not_say_its_light_counts_as_an_ordinary_one(double min, double peak, double expectedMin, double expectedPeak) =>
        DisplayLuminance.Usable(min, peak).Should().Be(new DisplayLuminance(expectedMin, expectedPeak));

    private sealed class FakeDevice : IDefaultProfileDevice
    {
        public string Key => "monitor-1";

        public string? Name { get; set; }

        public bool Refuse { get; set; }

        public string? Default() => Name;

        public void Remove(string profileName)
        {
            if (Refuse)
            {
                throw new UnauthorizedAccessException("refused");
            }

            Name = null;
        }

        public void MakeDefault(string profileName)
        {
            if (Refuse)
            {
                throw new UnauthorizedAccessException("refused");
            }

            Name = profileName;
        }
    }
}
