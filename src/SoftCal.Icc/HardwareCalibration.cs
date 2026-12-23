using SoftCal.Core.Color;

namespace SoftCal.Icc;

/// <summary>
/// Windows 11's hardware calibration ('MHC2', Microsoft's private tag): Windows itself applies it in the graphics card's
/// color pipeline to everything the display shows, as soon as the profile is the display's default, with nothing running
/// in the background. In the pipeline: sRGB decoding, a matrix in XYZ, sRGB encoding, then one curve per channel.
/// </summary>
/// <param name="Curves">The calibration curves, as 'vcgt' would hold them.</param>
/// <param name="XyzMatrix">Applied to the colors' XYZ (D65, as sRGB's); <see cref="Matrix3.Identity"/> changes nothing.</param>
/// <param name="MinNits">The display's black, in cd/m² (from its own data; Windows needs one).</param>
/// <param name="PeakNits">The display's white, in cd/m².</param>
public sealed record HardwareCalibration(VideoCardGamma Curves, Matrix3 XyzMatrix, double MinNits, double PeakNits)
{
    /// <summary>
    /// The matrix that shows sRGB colors as sRGB on a display with other primaries (a wide-gamut one shows them
    /// oversaturated otherwise). Grays and white are left exactly as they are: the colors are adapted to the display's
    /// own white.
    /// </summary>
    public static Matrix3 SrgbOn(RgbPrimaries display)
    {
        ArgumentNullException.ThrowIfNull(display);
        var srgb = RgbPrimaries.Srgb.RgbToXyz();
        return srgb * display.XyzToRgb() * ToWhiteOf(display);
    }

    /// <summary>What the display's primaries become with <see cref="SrgbOn"/>: sRGB's, adapted to its white.</summary>
    public static RgbPrimaries SrgbAsShownBy(RgbPrimaries display)
    {
        ArgumentNullException.ThrowIfNull(display);
        var adapt = ToWhiteOf(display);
        Chromaticity Adapted(Chromaticity primary) => Xyz.FromVec3(adapt * primary.ToXyz().ToVec3()).ToChromaticity();
        var srgb = RgbPrimaries.Srgb;
        return new RgbPrimaries(Adapted(srgb.Red), Adapted(srgb.Green), Adapted(srgb.Blue), display.White);
    }

    private static Matrix3 ToWhiteOf(RgbPrimaries display) =>
        ChromaticAdaptation.Bradford(RgbPrimaries.Srgb.White.ToXyz(), display.White.ToXyz());
}
