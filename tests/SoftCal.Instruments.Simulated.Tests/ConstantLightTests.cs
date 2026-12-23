using AwesomeAssertions;
using SoftCal.Core.Color;
using SoftCal.Core.Instruments;
using SoftCal.Core.Measurement;
using Xunit;

namespace SoftCal.Instruments.Simulated.Tests;

/// <summary>An OLED screen dims itself when much of it is bright: with the same total light for every patch, its readings
/// compare all the same.</summary>
public sealed class ConstantLightTests
{
    private const double Share = 0.2025;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<PatchSpec> Patches =>
    [
        new SolidPatch(DeviceRgb.Black),
        new SolidPatch(DeviceRgb.Gray(60)),
        new SolidPatch(DeviceRgb.Gray(186)),
        new SolidPatch(DeviceRgb.White),
        new SolidPatch(DeviceRgb.Primary(1, 255)),
        new HalftonePatch(DeviceRgb.White, DeviceRgb.Black, HalftoneGeometry.HorizontalLines),
    ];

    [Theory]
    [MemberData(nameof(Patches))]
    public void Every_patch_gives_the_screen_the_light_of_a_white_one(PatchSpec patch)
    {
        var light = ConstantLight.ScreenLight(patch, Share, ConstantLight.Surround(patch, Share));

        light.Should().BeApproximately(Share, 0.002);
    }

    [Fact]
    public void White_keeps_its_black_surround()
    {
        ConstantLight.Surround(new SolidPatch(DeviceRgb.White), Share).Should().Be(DeviceRgb.Black);
        ConstantLight.Surround(new SolidPatch(DeviceRgb.Black), 1).Should().Be(DeviceRgb.Black, "nothing is around a patch that fills the screen");
    }

    /// <summary>The grays matched against line patterns do not need it (both sides of a match give the same light); the
    /// brightest steps, read one after the other at one exposure, do.</summary>
    [Fact]
    public async Task A_screen_that_dims_itself_is_read_as_if_it_did_not()
    {
        var steady = await HighlightAsync(new SimulatedRigOptions());
        var held = await HighlightAsync(new SimulatedRigOptions { SelfDimming = 1.5, ConstantLight = true });
        var free = await HighlightAsync(new SimulatedRigOptions { SelfDimming = 1.5 });

        held.Should().BeApproximately(steady, 0.004);
        (free - steady).Should().BeGreaterThan(0.015, "white dims more than the step below it");
    }

    /// <summary>The reading of code 235 as a share of white's.</summary>
    private static async Task<double> HighlightAsync(SimulatedRigOptions options)
    {
        var camera = new SimulatedCameraOptions { Response = CameraResponse.Linear };
        var sim = new SimulatedRig(new SimulatedDisplay(new SimulatedDisplayOptions { Gamma = new Vec3(2.2, 2.2, 2.2) }), new SimulatedCamera(camera), options);
        await using var rig = new MeasurementRig(sim, sim, new RoiSpec()) { LatencySeconds = sim.Options.LatencySeconds };
        await sim.PrepareAsync(new LockRequest(), Token);
        var steps = await StepTest.ReadAsync(rig, [235, 255], new QuickPlanOptions().Readings, Token);
        return steps[0].Mean.Y / steps[1].Mean.Y;
    }
}
