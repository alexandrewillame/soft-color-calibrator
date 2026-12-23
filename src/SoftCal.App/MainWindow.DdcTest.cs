using System.Windows;
using SoftCal.App.Services;
using SoftCal.Windows.Ddc;
using SoftCal.Windows.Safety;

namespace SoftCal.App;

/// <summary>Step 2's Test button: shows the user, on the monitor itself, whether SoftCal can change its settings over
/// DDC/CI, before any measurement depends on it.</summary>
public partial class MainWindow
{
    private static readonly TimeSpan DdcTestHold = TimeSpan.FromSeconds(2);

    private async void TestDdc_Click(object sender, RoutedEventArgs e)
    {
        if (Simulated || Busy || SelectedMonitor is not { } monitor)
        {
            return;
        }

        _applying = new CancellationTokenSource();
        TestDdcButton.IsEnabled = false;
        ReadDdcButton.IsEnabled = false;
        DdcStatus.Text = Tr("Watch the monitor: its brightness changes for 2 seconds…");
        UpdateNavigation();
        var channels = DdcCiChannel.Open(monitor);
        try
        {
            if (channels.Count == 0)
            {
                Say(DdcTestOutcome.NoAnswer, false);
                return;
            }

            // A moment to look at the monitor before it changes.
            await Task.Delay(TimeSpan.FromSeconds(1), _applying.Token);
            Guardian.EnsureStarted();
            var result = await DdcTest.RunAsync(channels[0], AppSafety.Journal, DdcTestHold, _applying.Token);
            var seen = result.Outcome == DdcTestOutcome.Changed && MessageBox.Show(
                this,
                Tr(result.Darker ? "Did the monitor get darker for 2 seconds, then go back?" : "Did the monitor get brighter for 2 seconds, then go back?"),
                Tr("Test DDC/CI"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.Yes) == MessageBoxResult.Yes;
            Say(result.Outcome, seen);
        }
#pragma warning disable CA1031 // An async void handler must never let an error crash the app; it is shown.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            DdcStatus.Text = Tr("Test failed.");
            _profileNote = ("The DDC/CI test stopped: " + ex.Message, true);
        }
        finally
        {
            foreach (var channel in channels)
            {
                channel.Dispose();
            }

            _applying.Dispose();
            _applying = null;
            TestDdcButton.IsEnabled = !Simulated;
            ReadDdcButton.IsEnabled = !Simulated;
            UpdateNavigation();
        }
    }

    /// <summary>The test's answer: short beside the buttons, what to do under the table.</summary>
    private void Say(DdcTestOutcome outcome, bool seen)
    {
        const string ByHand = "SoftCal still works: it tells you each value to set in the monitor's menu.";
        (var status, _profileNote) = outcome switch
        {
            DdcTestOutcome.Changed when seen => ("DDC/CI works.", ("DDC/CI works: SoftCal can set this monitor's settings itself.", false)),
            DdcTestOutcome.Changed => (
                "DDC/CI: no visible change.",
                ("The monitor took the new brightness but the screen did not change. A picture mode may lock it (sRGB, ECO, a light sensor): choose a Standard or User mode and test again. " + ByHand, true)),
            DdcTestOutcome.NoAnswer => (
                "DDC/CI: no answer.",
                ("The monitor did not answer over DDC/CI. Turn DDC/CI on in its menu (often under Setup or System) and test again. Some docks, adapters and KVM switches do not pass it: try a direct cable. " + ByHand, true)),
            DdcTestOutcome.Unsupported => (
                "DDC/CI: no brightness control.",
                ("The monitor answers over DDC/CI but does not report its brightness. " + ByHand, true)),
            DdcTestOutcome.Refused => (
                "DDC/CI: change refused.",
                ("The monitor refused the new brightness. A picture mode may lock it (sRGB, ECO, a light sensor): choose a Standard or User mode and test again. " + ByHand, true)),
            _ => (
                "DDC/CI: not put back.",
                ("SoftCal could not put the brightness back: set it in the monitor's menu. SoftCal tries again when it closes.", true)),
        };
        DdcStatus.Text = Tr(status);
    }
}
