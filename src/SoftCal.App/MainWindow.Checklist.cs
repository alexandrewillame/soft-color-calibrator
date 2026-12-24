using System.Windows;
using System.Windows.Media;
using SoftCal.App.Services;
using SoftCal.Windows.OsState;

namespace SoftCal.App;

/// <summary>The first page (what is on in Windows and must be off to measure) and the last one (the same things, to turn
/// back on), from the same <see cref="Checklist"/>. Only what is or was on shows, and it follows what Windows tells.</summary>
public partial class MainWindow
{
    /// <summary>What the list on show was made from: it is made again only when that changes, so a button being used is
    /// not replaced under the pointer.</summary>
    private string? _checklistShown;

    /// <summary>The first page shows something that is on and must be off.</summary>
    private bool _toTurnOff;

    private void ShowChecklist()
    {
        if (_step is not (StartIndex or FinishIndex))
        {
            return;
        }

        // On the simulator nothing on this PC matters: the page only says what a real run shows here.
        var states = Simulated ? new Dictionary<ChecklistId, bool>() : Checklist.ReadStates();
        var shown = $"{_step} {Simulated} {string.Join(' ', states.OrderBy(s => s.Key))}";
        if (shown == _checklistShown)
        {
            return;
        }

        _checklistShown = shown;
        var start = _step == StartIndex;
        var rows = Simulated ? [] : Checklist.ToShow(states).Select(Row).ToList();
        var nothing = !Simulated && rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (start)
        {
            StartList.ItemsSource = rows;
            StartNothing.Visibility = nothing;
            StartWindows.Visibility = Simulated ? Visibility.Collapsed : Visibility.Visible;
            _toTurnOff = states.Values.Any(on => on);
        }
        else
        {
            FinishList.ItemsSource = rows;
            FinishNothing.Visibility = nothing;
        }

        UpdateGuides();

        ChecklistRow Row(ChecklistItem item)
        {
            bool? on = states.TryGetValue(item.Id, out var state) ? state : null;
            var (label, brush) = (start, on) switch
            {
                (true, true) => ("On now", "WarnBrush"),
                (true, false) => ("✓ Off", "GoodBrush"),
                (true, null) when Checklist.WasOn(item.Id) => ("✓ Off", "GoodBrush"),
                (true, null) => ("Check that it is off", "WarnBrush"),
                (false, true) => ("✓ On", "GoodBrush"),
                _ when Checklist.WasOn(item.Id) => ("Was on before", "WarnBrush"),
                _ => (string.Empty, "TextDimBrush"),
            };

            // The button goes once there is nothing left to change.
            var settings = on == !start ? null : item.Settings;
            return new ChecklistRow(Tr(item.Name), Tr(start ? item.Why : item.After), Tr(label), (Brush)FindResource(brush), settings);
        }
    }

    private void ChecklistAction_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ChecklistRow { Settings: { } settings })
        {
            Open(settings);
        }
    }

    /// <summary>A line as shown.</summary>
    internal sealed record ChecklistRow(string Title, string Text, string StateText, Brush StateBrush, PreflightAction? Settings)
    {
        public Visibility ActionVisibility => Settings is null ? Visibility.Collapsed : Visibility.Visible;

        public string? ActionLabel => Tr(Settings?.Label);
    }
}
