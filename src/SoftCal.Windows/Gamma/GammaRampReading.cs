namespace SoftCal.Windows.Gamma;

/// <summary>Reads a gamma ramp that may not be readable yet.</summary>
public static class GammaRampReading
{
    /// <summary>After HDR or Auto Color Management was switched: the display is set up again, and a TV can stay dark for
    /// several seconds. Until it is back, some graphics drivers refuse to read its ramp (issue 3).</summary>
    public static readonly TimeSpan AfterSwitch = TimeSpan.FromSeconds(15);

    /// <summary>When nothing was switched: long enough for a passing refusal.</summary>
    public static readonly TimeSpan Otherwise = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan Between = TimeSpan.FromMilliseconds(250);

    /// <summary>The display's ramp as soon as it can be read, or null when it still cannot after
    /// <paramref name="timeout"/>: some drivers never give it, so the caller must do without.</summary>
    public static async Task<GammaRamp?> ReadWhenReadyAsync(this IGammaRampDevice device, TimeSpan timeout, CancellationToken cancellationToken, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        var time = clock ?? TimeProvider.System;
        var start = time.GetTimestamp();
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return device.Read();
            }
            catch (InvalidOperationException)
            {
                if (time.GetElapsedTime(start) >= timeout)
                {
                    return null;
                }
            }

            await Task.Delay(Between, time, cancellationToken).ConfigureAwait(false);
        }
    }
}
