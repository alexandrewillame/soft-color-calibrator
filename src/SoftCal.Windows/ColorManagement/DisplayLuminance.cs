using Vortice.DXGI;

namespace SoftCal.Windows.ColorManagement;

/// <summary>The darkest and brightest light a display says it can show, in cd/m² (its EDID's, or Windows' guess).</summary>
public readonly record struct DisplayLuminance(double MinNits, double PeakNits)
{
    /// <summary>An ordinary SDR monitor, for a display that says nothing.</summary>
    public static DisplayLuminance Typical => new(0.25, 250);

    /// <summary>What Windows reports for the display named <paramref name="deviceName"/>; <see cref="Typical"/> when it
    /// reports nothing usable.</summary>
    public static DisplayLuminance Of(string deviceName)
    {
        if (DXGI.CreateDXGIFactory1(out IDXGIFactory1? factory).Failure || factory is null)
        {
            return Typical;
        }

        using (factory)
        {
            for (uint a = 0; factory.EnumAdapters1(a, out var adapter).Success; a++)
            {
                using (adapter)
                {
                    for (uint o = 0; adapter.EnumOutputs(o, out var output).Success; o++)
                    {
                        using (output)
                        {
                            if (!output.Description.DeviceName.Equals(deviceName, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            using var output6 = output.QueryInterfaceOrNull<IDXGIOutput6>();
                            return output6 is null ? Typical : Usable(output6.Description1.MinLuminance, output6.Description1.MaxLuminance);
                        }
                    }
                }
            }
        }

        return Typical;
    }

    internal static DisplayLuminance Usable(double min, double peak) =>
        double.IsFinite(min) && double.IsFinite(peak) && min >= 0 && peak is >= 40 and <= 10_000 && min < peak / 10
            ? new DisplayLuminance(min, peak)
            : Typical;
}
