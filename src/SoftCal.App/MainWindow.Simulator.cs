using System.IO;
using System.Windows;
using SoftCal.App.Services;

namespace SoftCal.App;

/// <summary>
/// The simulator: every page with a pretend monitor and camera, to see how SoftCal works. It must never be taken for
/// the real thing: a red frame and a banner say what it is on every page, the monitor is named as pretend, and its
/// settings are filled in, so each page can be left with Next.
/// </summary>
public partial class MainWindow
{
    /// <summary>The pretend monitor's settings at the start: a bright, slightly green screen with something to improve.</summary>
    internal static MonitorSettings PretendMonitor { get; } = new()
    {
        Brightness = 35,
        Contrast = 65,
        ColorPreset = "User",
        RedGain = 92,
        GreenGain = 92,
        BlueGain = 92,
    };

    /// <summary>
    /// The simulator and the real display are two worlds: switching starts again from the first page for the one chosen,
    /// and nothing measured, placed or typed for the other is used (a real run never starts from the demo's values, nor
    /// saves them as the real monitor's). The page's edits are kept for the mode they were made in; an advanced screen
    /// is prepared again for the new mode.
    /// </summary>
    private void Simulated_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        if (_step == MonitorIndex && _formKey is { } previousKey && ValidateMonitorForm() is null)
        {
            Profiles.SaveCurrent(previousKey, CurrentMonitorSettings());
        }

        ShowSimulatorState();
        CloseAim();
        ResetLaterSteps();
        RefreshPreflight();
        ListReferences();
        LoadMonitorSettings();

        // Every page is to be gone through again in the other world.
        _reached = StartIndex;
        if (_step < MainSteps)
        {
            GoTo(StartIndex);
        }
        else
        {
            _cameFrom = StartIndex;
            OnEnter(_step);
        }

        CheckBlockers();
        UpdateNavigation();
    }

    private void LeaveSimulator_Click(object sender, RoutedEventArgs e) => SimulatedCheck.IsChecked = false;

    /// <summary>The frame, the banner and the title, and on the monitor page the pretend monitor in place of the list of
    /// displays and the DDC/CI buttons. The pretend monitor starts from its first settings each time.</summary>
    private void ShowSimulatorState()
    {
        var (shown, hidden) = Simulated ? (Visibility.Visible, Visibility.Collapsed) : (Visibility.Collapsed, Visibility.Visible);
        SimulatorBanner.Visibility = shown;
        SimulatorFrame.Visibility = shown;
        SimulatedMonitorText.Visibility = shown;
        MonitorList.Visibility = hidden;
        ReadDdcButton.Visibility = hidden;
        TestDdcButton.Visibility = hidden;
        PanelLookupButton.Visibility = hidden;
        CameraReadyCheck.Visibility = hidden;
        Title = Simulated ? TrFormat("{0} - simulator", "Soft Color Calibrator") : "Soft Color Calibrator";
        DdcStatus.Text = Simulated ? Tr(SimulatorValues) : string.Empty;
        if (Simulated)
        {
            try
            {
                Profiles.StartAgain("simulated", PretendMonitor);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _profileNote = ("Not saved: " + ex.Message, true);
            }
        }
    }
}
