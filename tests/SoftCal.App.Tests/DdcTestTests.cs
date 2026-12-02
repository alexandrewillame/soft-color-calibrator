using System.IO;
using AwesomeAssertions;
using SoftCal.App.Services;
using SoftCal.Windows.Ddc;
using SoftCal.Windows.Safety;
using Xunit;

namespace SoftCal.App.Tests;

/// <summary>Step 1's DDC/CI test: Brightness moved far enough to see, then always put back.</summary>
public sealed class DdcTestTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "softcal-ddctest-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(90u, 100u, 20u)]
    [InlineData(50u, 100u, 20u)]
    [InlineData(10u, 100u, 90u)]
    [InlineData(0u, 0u, 90u)]
    public void The_test_value_is_far_from_the_current_one(uint current, uint maximum, uint expected)
    {
        DdcTest.TestValue(current, maximum).Should().Be(expected);
    }

    [Fact]
    public async Task A_monitor_that_takes_the_change_is_shown_it_and_put_back()
    {
        var channel = new FakeChannel { Brightness = 80 };
        var journal = new StateJournal(_directory);

        var result = await DdcTest.RunAsync(channel, journal, TimeSpan.Zero, CancellationToken.None);

        result.Should().Be(new DdcTestResult(DdcTestOutcome.Changed, 80, 20, Darker: true));
        channel.Writes.Should().Equal(20u, 80u);
        channel.Brightness.Should().Be(80);
        journal.Contains(DdcValueGuard.JournalKind, DdcValueGuard.EntryKey(channel.Key, DdcTest.Brightness)).Should().BeFalse();
    }

    [Fact]
    public async Task A_monitor_without_brightness_is_not_written()
    {
        var channel = new FakeChannel { Brightness = null };

        var result = await DdcTest.RunAsync(channel, new StateJournal(_directory), TimeSpan.Zero, CancellationToken.None);

        result.Outcome.Should().Be(DdcTestOutcome.Unsupported);
        channel.Writes.Should().BeEmpty();
    }

    [Fact]
    public async Task A_refused_change_is_reported_and_the_original_written_back()
    {
        var channel = new FakeChannel { Brightness = 30, Locked = true };

        var result = await DdcTest.RunAsync(channel, new StateJournal(_directory), TimeSpan.Zero, CancellationToken.None);

        result.Outcome.Should().Be(DdcTestOutcome.Refused);
        channel.Writes.Should().Equal(90u, 30u);
    }

    [Fact]
    public async Task A_cancelled_test_still_puts_the_brightness_back()
    {
        var channel = new FakeChannel { Brightness = 70 };
        using var cancel = new CancellationTokenSource();
        var run = DdcTest.RunAsync(channel, new StateJournal(_directory), TimeSpan.FromSeconds(30), cancel.Token);
        await Task.Delay(500, TestContext.Current.CancellationToken);

        await cancel.CancelAsync();
        var act = async () => await run;

        await act.Should().ThrowAsync<OperationCanceledException>();
        channel.Brightness.Should().Be(70);
    }

    /// <summary>A monitor with only Brightness; a locked one ignores writes (they do not read back).</summary>
    private sealed class FakeChannel : IVcpChannel
    {
        public uint? Brightness { get; set; }

        public bool Locked { get; init; }

        public List<uint> Writes { get; } = [];

        public string Key => @"\\?\DISPLAY#TEST0001#1&2&0&UID1#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}|0";

        public Task<VcpValue?> ReadAsync(byte code, CancellationToken cancellationToken) =>
            Task.FromResult(code == DdcTest.Brightness && Brightness is { } b ? new VcpValue(b, 100) : (VcpValue?)null);

        public Task<bool> WriteAsync(byte code, uint value, CancellationToken cancellationToken)
        {
            if (code != DdcTest.Brightness || Brightness is null)
            {
                return Task.FromResult(false);
            }

            Writes.Add(value);
            if (!Locked)
            {
                Brightness = value;
            }

            return Task.FromResult(true);
        }

        public void Dispose()
        {
        }
    }
}
