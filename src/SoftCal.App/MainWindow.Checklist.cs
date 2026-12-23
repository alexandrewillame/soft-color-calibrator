using System.Windows;
using System.Windows.Media;
using SoftCal.App.Services;
using SoftCal.Windows.OsState;

namespace SoftCal.App;

/// <summary>The first page (what to see to before measuring) and the last one (what to put back), from the same
/// <see cref="Checklist"/>. Both follow what Windows tells while they show.</summary>
public partial class MainWindow
{
    /// <summary>What the list on show was made from: it is made again only when that changes, so a tick or a button being
    /// used is not replaced under the pointer.</summary>
    private string? _checklistShown;

    private void ShowChecklist()
    {
        if (_step is not (StartIndex or FinishIndex))
        {
            return;
        }

        // On the simulator nothing on this PC matters: the list shows what a real run asks, without its state or buttons.
        var states = Simulated ? new Dictionary<ChecklistId, bool>() : Checklist.ReadStates();
        var shown = $"{_step} {Simulated} {string.Join(' ', states.OrderBy(s => s.Key))}";
        if (shown == _checklistShown)
        {
            return;
        }

        _checklistShown = shown;
        if (_step == StartIndex)
        {
            StartList.ItemsSource = Checklist.Items.Select(i => Row(i, i.Before, i.BeforeHow, tick: true)).ToList();
        }
        else
        {
            // What was on before measuring first.
            FinishList.ItemsSource = Checklist.Items.Where(i => i.After is not null)
                .OrderByDescending(i => !Simulated && Checklist.WasOn(i.Id))
                .Select(i => Row(i, i.After!, i.AfterHow!, tick: false)).ToList();
            OldSettingsCard.Visibility = _result is null ? Visibility.Collapsed : Visibility.Visible;
        }

        ChecklistRow Row(ChecklistItem item, string title, string text, bool tick)
        {
            bool? on = states.TryGetValue(item.Id, out var state) ? state : null;
            var (label, brush) = (tick, on) switch
            {
                (true, true) => ("On now", "WarnBrush"),
                (true, false) => ("✓ Off", "GoodBrush"),
                (false, true) => ("✓ On", "GoodBrush"),
                (false, _) when !Simulated && Checklist.WasOn(item.Id) => ("Was on before", "WarnBrush"),
                _ => (string.Empty, "TextDimBrush"),
            };
            return new ChecklistRow(item.Id, Tr(title), Tr(text), Tr(label), (Brush)FindResource(brush), item.Settings, tick, on, !Simulated);
        }
    }

    private void ChecklistAction_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ChecklistRow { Settings: { } settings })
        {
            Open(settings);
        }
    }

    private void ShowResult_Click(object sender, RoutedEventArgs e) => GoTo(ResultIndex);

    /// <summary>A line as shown. Its tick: the user's, or by itself when Windows says the thing is off.</summary>
    internal sealed record ChecklistRow(ChecklistId Id, string Title, string Text, string StateText, Brush StateBrush, PreflightAction? Settings, bool HasTick, bool? On, bool ActionEnabled)
    {
        public Visibility TickVisibility => HasTick ? Visibility.Visible : Visibility.Collapsed;

        public Visibility ActionVisibility => Settings is null ? Visibility.Collapsed : Visibility.Visible;

        public string? ActionLabel => Tr(Settings?.Label);

        public bool Ticked
        {
            get => On is not true && (On is false || Checklist.Ticked.Contains(Id));
            set => _ = value ? Checklist.Ticked.Add(Id) : Checklist.Ticked.Remove(Id);
        }
    }
}
