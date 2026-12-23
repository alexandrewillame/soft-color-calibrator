using System.Buffers.Binary;
using System.Text;
using AwesomeAssertions;
using SoftCal.Core.Color;
using Xunit;

namespace SoftCal.Icc.Tests;

public sealed class IccProfileTests
{
    private static readonly DateTime Created = new(2026, 10, 17, 20, 15, 0, DateTimeKind.Utc);

    /// <summary>An sRGB-like display at γ 2.2 with a small blue-boosting calibration curve.</summary>
    private static IccProfile Sample()
    {
        double[] Curve(double gamma) => [.. Enumerable.Range(0, 256).Select(i => Math.Pow(i / 255.0, gamma))];
        ushort[] Ramp(double scale) => [.. Enumerable.Range(0, 256).Select(i => (ushort)Math.Round(Math.Min(65535, i * 257 * scale)))];
        return IccProfile.ForDisplay(
            "BenQ XL2720 (1-DESK) — SoftCal 2026-10-17",
            RgbPrimaries.Srgb,
            [Curve(2.2), Curve(2.2), Curve(2.2)],
            new VideoCardGamma(Ramp(0.98), Ramp(0.99), Ramp(1.0)),
            Created);
    }

    [Fact]
    public void A_profile_reads_back_as_written()
    {
        var profile = Sample();

        var back = IccReader.Read(IccWriter.Write(profile));

        back.Description.Should().Be("BenQ XL2720 (1-DESK) ? SoftCal 2026-10-17", "v2 text is ASCII; the dash becomes '?'");
        back.CreatedUtc.Should().Be(Created);
        back.MediaWhite.X.Should().BeApproximately(profile.MediaWhite.X, 1e-4);
        back.MediaWhite.Z.Should().BeApproximately(profile.MediaWhite.Z, 1e-4);
        back.RedColorant.X.Should().BeApproximately(profile.RedColorant.X, 1e-4);
        back.BlueColorant.Z.Should().BeApproximately(profile.BlueColorant.Z, 1e-4);
        back.Adaptation.M11.Should().BeApproximately(profile.Adaptation.M11, 1e-4);
        back.ToneCurves.Should().HaveCount(3);
        back.ToneCurves[1].Should().HaveCount(IccWriter.CurveEntries);
        back.ToneCurves[1][IccWriter.CurveEntries / 2].Should().BeApproximately(Math.Pow(0.5, 2.2), 2e-3);
        back.Vcgt!.Red.Should().Equal(profile.Vcgt!.Red);
        back.Vcgt.Blue.Should().Equal(profile.Vcgt.Blue);
    }

    [Fact]
    public void The_file_follows_the_icc_layout()
    {
        var bytes = IccWriter.Write(Sample());

        BinaryPrimitives.ReadUInt32BigEndian(bytes).Should().Be((uint)bytes.Length, "the header's size field is the file size");
        (bytes.Length % 4).Should().Be(0);
        Encoding.ASCII.GetString(bytes, 36, 4).Should().Be("acsp");
        Encoding.ASCII.GetString(bytes, 12, 12).Should().Be("mntrRGB XYZ ");
        BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8)).Should().Be(0x02400000u, "version 2.4.0");
        BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(68)).Should().Be(0x0000F6D6, "the PCS illuminant is ICC's D50");
        var count = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(128));
        for (var i = 0; i < count; i++)
        {
            var offset = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(132 + (12 * i) + 4));
            (offset % 4).Should().Be(0, "every tag starts on a 4-byte boundary");
        }
    }

    [Fact]
    public void The_colorants_add_up_to_d50_and_the_white_stays_the_displays()
    {
        var profile = Sample();
        var sum = profile.RedColorant + profile.GreenColorant + profile.BlueColorant;

        sum.X.Should().BeApproximately(Illuminants.IccD50.X, 1e-4);
        sum.Y.Should().BeApproximately(1, 1e-4);
        sum.Z.Should().BeApproximately(Illuminants.IccD50.Z, 1e-4);
        profile.MediaWhite.ToChromaticity().X.Should().BeApproximately(0.3127, 1e-4);
    }

    [Fact]
    public void A_hardware_calibration_reads_back_as_written()
    {
        var curves = Sample().Vcgt!;
        var matrix = HardwareCalibration.SrgbOn(RgbPrimaries.DisplayP3);
        var profile = Sample() with { Vcgt = null, Hardware = new HardwareCalibration(curves, matrix, 0.25, 320) };

        var back = IccReader.Read(IccWriter.Write(profile));

        back.Vcgt.Should().BeNull("the curves must never be applied twice");
        back.Hardware!.Curves.Red.Zip(curves.Red).Should().OnlyContain(p => Math.Abs(p.First - p.Second) <= 1);
        back.Hardware.MinNits.Should().BeApproximately(0.25, 1e-4);
        back.Hardware.PeakNits.Should().BeApproximately(320, 1e-4);
        back.Hardware.XyzMatrix.M12.Should().BeApproximately(matrix.M12, 1e-4);
        back.Hardware.XyzMatrix.M31.Should().BeApproximately(matrix.M31, 1e-4);
        IccReader.Read(IccWriter.Write(Sample())).Hardware.Should().BeNull();
    }

    /// <summary>Where Windows looks: Microsoft's documented MHC2 structure, offsets counted from the tag's start.</summary>
    [Fact]
    public void The_hardware_tag_follows_Microsofts_layout()
    {
        var bytes = IccWriter.Write(Sample() with { Vcgt = null, Hardware = new HardwareCalibration(VideoCardGamma.Identity, Matrix3.Identity, 0.5, 300) });

        var tag = Tag(bytes, "MHC2");
        Encoding.ASCII.GetString(tag, 0, 4).Should().Be("MHC2");
        int Int(int at) => BinaryPrimitives.ReadInt32BigEndian(tag.AsSpan(at));
        Int(4).Should().Be(0);
        Int(8).Should().Be(256);
        Int(12).Should().Be(0x8000);
        Int(16).Should().Be(300 << 16);
        var matrix = Int(20);
        Enumerable.Range(0, 12).Select(i => Int(matrix + (4 * i))).Should().Equal(65536, 0, 0, 0, 0, 65536, 0, 0, 0, 0, 65536, 0);
        for (var c = 0; c < 3; c++)
        {
            var curve = Int(24 + (4 * c));
            Encoding.ASCII.GetString(tag, curve, 4).Should().Be("sf32");
            Int(curve + 8).Should().Be(0);
            Int(curve + 8 + (4 * 255)).Should().Be(65536, "a full signal stays full");
        }

        Encoding.ASCII.GetString(Tag(bytes, "lumi"), 0, 4).Should().Be("XYZ ");
    }

    [Fact]
    public void Keeping_to_sRGB_leaves_grays_alone_and_shows_sRGB_green_on_a_wider_display()
    {
        // A wide-gamut display with a white of its own.
        var display = RgbPrimaries.AdobeRgb with { White = new Chromaticity(0.306, 0.322) };
        var srgb = RgbPrimaries.Srgb.RgbToXyz();

        // What the pipeline does to linear sRGB drive: to XYZ, the matrix, back to drive.
        var drive = srgb.Inverse() * HardwareCalibration.SrgbOn(display) * srgb;
        var white = drive * Vec3.One;
        var green = Xyz.FromVec3(display.RgbToXyz() * (drive * new Vec3(0, 1, 0))).ToChromaticity();

        white.X.Should().BeApproximately(1, 1e-9);
        white.Y.Should().BeApproximately(1, 1e-9);
        white.Z.Should().BeApproximately(1, 1e-9);
        var expected = HardwareCalibration.SrgbAsShownBy(display).Green;
        green.X.Should().BeApproximately(expected.X, 1e-9);
        green.Y.Should().BeApproximately(expected.Y, 1e-9);
        expected.X.Should().BeApproximately(0.30, 0.01, "sRGB's green, adapted to the display's white");
    }

    private static byte[] Tag(byte[] bytes, string signature)
    {
        var count = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(128));
        for (var i = 0; i < count; i++)
        {
            var entry = bytes.AsSpan(132 + (12 * i));
            if (Encoding.ASCII.GetString(entry[..4]) == signature)
            {
                return bytes.AsSpan((int)BinaryPrimitives.ReadUInt32BigEndian(entry[4..]), (int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..])).ToArray();
            }
        }

        throw new InvalidOperationException($"No {signature} tag.");
    }

    [Fact]
    public void Bytes_that_are_not_a_profile_are_refused()
    {
        var act = () => IccReader.Read(new byte[200]);

        act.Should().Throw<IccFormatException>();
    }
}
