using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;

namespace SoftCal.App;

/// <summary>Puts the text written in a window's XAML (in English) into the language shown. Text set later by the code
/// goes through <c>Tr</c> there.</summary>
internal static class WindowTexts
{
    /// <summary>Called once, right after <c>InitializeComponent</c>.</summary>
    public static void Translate(DependencyObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Translate(root, AutomationProperties.NameProperty);
        Translate(root, AutomationProperties.HelpTextProperty);
        Translate(root, FrameworkElement.ToolTipProperty);
        switch (root)
        {
            case TextBlock:
                Translate(root, TextBlock.TextProperty);
                break;
            case Run:
                Translate(root, Run.TextProperty);
                break;
            case Window window:
                Translate(root, Window.TitleProperty);

                if (RightToLeft)
                {
                    // Without the language: told that it is Arabic, WPF shows "89 / 83 / 91" as "91 / 83 / 89" whatever marks
                    // the text has (see Texts.Directed), and some digits in another script than the monitor's menu.
                    window.FlowDirection = FlowDirection.RightToLeft;
                }
                else
                {
                    // Which fonts Windows picks: Japanese and Chinese draw the same characters differently.
                    window.Language = XmlLanguage.GetLanguage(SoftCal.Languages.Texts.Language.Code);
                }

                break;
            case HeaderedContentControl:
                Translate(root, HeaderedContentControl.HeaderProperty);
                break;
            case ContentControl:
                Translate(root, ContentControl.ContentProperty);
                break;
            case ListView { View: GridView table }:
                foreach (var column in table.Columns)
                {
                    Translate(column, GridViewColumn.HeaderProperty);
                }

                break;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().ToList())
        {
            Translate(child);
        }
    }

    /// <summary>Only a text written on the element itself: not a binding, nor what a style gives.</summary>
    private static void Translate(DependencyObject element, DependencyProperty property)
    {
        if (element.ReadLocalValue(property) is string { Length: > 0 } english)
        {
            element.SetValue(property, Tr(english));
        }
    }
}

/// <summary>Windows' message boxes, in this app's namespace so that they are the ones used here: they do not follow the
/// window's direction by themselves.</summary>
internal static class MessageBox
{
    private static MessageBoxOptions Direction => RightToLeft ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None;

    public static MessageBoxResult Show(Window owner, string text, string title, MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None, MessageBoxResult preset = MessageBoxResult.None) =>
        System.Windows.MessageBox.Show(owner, text, title, buttons, image, preset, Direction);

    public static MessageBoxResult Show(string text, string title, MessageBoxButton buttons, MessageBoxImage image) =>
        System.Windows.MessageBox.Show(text, title, buttons, image, MessageBoxResult.None, Direction);
}
