using System.Windows;
using System.Windows.Controls;
using SoftCal.App.Services;
using SoftCal.Languages;

namespace SoftCal.App;

/// <summary>The language list, at the bottom of the menu.</summary>
public partial class MainWindow
{
    private void ListLanguages()
    {
        LanguageBox.ItemsSource = Texts.Languages;
        LanguageBox.SelectedItem = Texts.Language;
    }

    /// <summary>Another language: the window opens again in it, in the same place, on step 1 (still the simulator if it
    /// was). Asks first when something measured is on show, which the new window does not have.</summary>
    private void Language_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || LanguageBox.SelectedItem is not AppLanguage chosen || chosen == Texts.Language)
        {
            return;
        }

        if (Busy || (HasResults && MessageBox.Show(
                this,
                Tr("SoftCal opens again in the new language, on step 1. The results on show close; their files stay saved."),
                Title,
                MessageBoxButton.OKCancel,
                MessageBoxImage.Question) != MessageBoxResult.OK))
        {
            LanguageBox.SelectedItem = Texts.Language;
            return;
        }

        LanguageChoice.Save(chosen.Code);
        OnLeave(_step);
        Texts.Use(chosen.Code);
        var next = new MainWindow
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = RestoreBounds.Left,
            Top = RestoreBounds.Top,
            Width = RestoreBounds.Width,
            Height = RestoreBounds.Height,
            WindowState = WindowState,
        };
        next.SimulatedCheck.IsChecked = Simulated;

        // Made before this one closes: the app ends with its last window.
        Application.Current.MainWindow = next;
        Close();
        next.Show();
    }

    private bool HasResults => _result is not null || _report is not null || _calibration is not null;
}
