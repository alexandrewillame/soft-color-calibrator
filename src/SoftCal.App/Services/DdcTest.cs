using SoftCal.Windows.Ddc;
using SoftCal.Windows.Safety;

namespace SoftCal.App.Services;

/// <summary>How a DDC/CI test went, before the user says whether they saw the screen change.</summary>
internal enum DdcTestOutcome
{
    /// <summary>Brightness was changed, read back, and put back: the user is asked whether the screen changed.</summary>
    Changed,

    /// <summary>No physical monitor answered behind the display (DDC/CI off, or not passed by the cable or dock).</summary>
    NoAnswer,

    /// <summary>The monitor answers but does not report Brightness.</summary>
    Unsupported,

    /// <summary>The monitor refused the new Brightness, or it did not read back (often a locked picture mode).</summary>
    Refused,

    /// <summary>The change was shown, but the original Brightness could not be written back.</summary>
    NotPutBack,
}

/// <summary>The test's result: what happened, Brightness before and during the test, and whether the screen got darker.</summary>
internal sealed record DdcTestResult(DdcTestOutcome Outcome, uint Before = 0, uint Shown = 0, bool Darker = false);

/// <summary>
/// Checks that SoftCal can change this monitor's settings: Brightness (VCP 0x10) is moved far enough to see, held for a
/// moment, then put back. Every write goes through <see cref="DdcValueGuard"/>, so a crash during the test puts the
/// original back too. Brightness is used because every DDC/CI monitor has it and the change is obvious; Red, Green and
/// Blue may be locked outside the monitor's User mode, which the white match detects on its own.
/// </summary>
internal static class DdcTest
{
    public const byte Brightness = 0x10;

    /// <summary>The value to show: about a fifth of the range when Brightness is in the upper half, otherwise near the
    /// top, so the change covers at least 40 % of the range.</summary>
    public static uint TestValue(uint current, uint maximum)
    {
        var max = maximum == 0 ? 100u : maximum;
        return current >= max / 2 ? (uint)Math.Round(max * 0.2) : (uint)Math.Round(max * 0.9);
    }

    public static async Task<DdcTestResult> RunAsync(IVcpChannel channel, StateJournal journal, TimeSpan hold, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(channel);
        if (await channel.ReadAsync(Brightness, cancellationToken).ConfigureAwait(false) is not { } before)
        {
            return new DdcTestResult(DdcTestOutcome.Unsupported);
        }

        var shown = TestValue(before.Current, before.Maximum);
        var guard = new DdcValueGuard(channel, journal);
        DdcWriteOutcome outcome;
        try
        {
            outcome = await guard.SetAsync(Brightness, shown, cancellationToken).ConfigureAwait(false);
            if (outcome == DdcWriteOutcome.Applied)
            {
                await Task.Delay(hold, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            // Put back even when cancelled or refused: a refused write may still have changed the monitor.
            await guard.RestoreAsync(CancellationToken.None).ConfigureAwait(false);
        }

        if (guard.Originals.Count > 0)
        {
            return new DdcTestResult(DdcTestOutcome.NotPutBack, before.Current, shown, shown < before.Current);
        }

        return outcome switch
        {
            DdcWriteOutcome.Applied => new DdcTestResult(DdcTestOutcome.Changed, before.Current, shown, shown < before.Current),
            DdcWriteOutcome.Unsupported => new DdcTestResult(DdcTestOutcome.Unsupported, before.Current),
            _ => new DdcTestResult(DdcTestOutcome.Refused, before.Current, shown, shown < before.Current),
        };
    }
}
