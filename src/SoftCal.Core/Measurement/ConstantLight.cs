namespace SoftCal.Core.Measurement;

/// <summary>
/// Keeps the screen's total light the same whatever patch it shows, by the gray around the patch. An OLED screen dims
/// itself when much of it is bright: with black around every patch, white is dimmed more than the grays, so the brightest
/// steps read closer together than they are, and white less far from black. With the same total light for every patch,
/// it dims by the same amount for all of them, which cancels out (every reading is compared with others).
/// </summary>
public static class ConstantLight
{
    /// <summary>The tone curve assumed for the balance: a display close to it stays within a few percent, and the
    /// dimming follows the total light only weakly.</summary>
    private const double Gamma = 2.2;

    /// <summary>
    /// The gray to show around <paramref name="patch"/>, which covers <paramref name="share"/> of the screen (0–1): with
    /// it, the screen's light is that of a white patch on black, the most any patch gives. Black around white; a middle
    /// gray around black.
    /// </summary>
    public static DeviceRgb Surround(PatchSpec patch, double share)
    {
        ArgumentNullException.ThrowIfNull(patch);
        if (share is not (> 0 and < 1))
        {
            return DeviceRgb.Black;
        }

        var missing = share * (1 - LightOf(patch));
        return DeviceRgb.Gray((byte)Math.Round(255 * Math.Pow(Math.Clamp(missing / (1 - share), 0, 1), 1 / Gamma)));
    }

    /// <summary>The screen's average light (0–1) with <paramref name="patch"/> over <paramref name="share"/> of it and
    /// <paramref name="surround"/> around.</summary>
    public static double ScreenLight(PatchSpec patch, double share, DeviceRgb surround) => (LightOf(patch) * share) + (Light(surround) * (1 - share));

    private static double LightOf(PatchSpec patch) => patch switch
    {
        SolidPatch solid => Light(solid.Color),
        HalftonePatch halftone => (Light(halftone.On) * halftone.OnFraction) + (Light(halftone.Off) * (1 - halftone.OnFraction)),
        _ => 0,
    };

    private static double Light(DeviceRgb color) => (Math.Pow(color.R / 255.0, Gamma) + Math.Pow(color.G / 255.0, Gamma) + Math.Pow(color.B / 255.0, Gamma)) / 3;
}
