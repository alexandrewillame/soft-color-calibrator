using System.Globalization;
using System.Text.RegularExpressions;

namespace SoftCal.Languages;

/// <summary>
/// SoftCal's on-screen text in the language chosen. The code is written in English, and English text becomes the
/// user's language where it reaches the screen: <c>Status.Text = Tr($"Connected to {phone}.")</c>. Logs, reports and
/// saved files stay in English, so a problem report reads the same whoever sends it.
/// <para>
/// A language file maps English text to its translation. A key with places ("Connected to {0}.") matches the finished
/// text, and what stands in each place is carried over (translated too when it is itself a known text). Text made of
/// several sentences is matched whole, then sentence by sentence. Text without a translation is shown in English.
/// </para>
/// </summary>
public static partial class Texts
{
    /// <summary>The languages, English first, then by their own names. A new one needs its file in Languages\ and a line
    /// here.</summary>
    public static IReadOnlyList<AppLanguage> Languages { get; } =
    [
        Translation.English.Language,
        new("ar", "العربية"),
        new("de", "Deutsch"),
        new("es", "Español"),
        new("fr", "Français"),
        new("ja", "日本語"),
        new("ko", "한국어"),
        new("pt-BR", "Português (Brasil)"),
        new("ru", "Русский"),
        new("tr", "Türkçe"),
        new("zh-Hans", "简体中文"),
    ];

    private static volatile Translation _current = Translation.English;

    /// <summary>The language shown.</summary>
    public static AppLanguage Language => _current.Language;

    /// <summary>The language shown is written from right to left: the windows are laid out that way too.</summary>
    public static bool RightToLeft => Language.Code == "ar";

    /// <summary>From one value to the next ("31 → 28"), in the direction the language is read.</summary>
    public static string Arrow => RightToLeft ? "←" : "→";

    /// <summary>Shows <paramref name="code"/>'s language from now on (one of <see cref="Languages"/>; English if it is
    /// not one).</summary>
    public static void Use(string code)
    {
        var language = Languages.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase)) ?? Languages[0];
        if (language != _current.Language)
        {
            _current = Translation.Load(language);
        }
    }

    /// <summary>The language for a system set to <paramref name="culture"/>: the same language, whatever the country
    /// (Portuguese and Simplified Chinese have one version each); English when SoftCal does not have it.</summary>
    public static string CodeFor(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return CodeFor(culture.Name);
    }

    /// <summary>The same for a language's name as systems write it ("fr-CA", "zh-Hans-CN").</summary>
    public static string CodeFor(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        // Traditional Chinese readers are better served by English than by the other script.
        if (name.Contains("Hant", StringComparison.OrdinalIgnoreCase) || name is "zh-TW" or "zh-HK" or "zh-MO")
        {
            return "en";
        }

        return Languages.FirstOrDefault(l => l.Code.Split('-')[0].Equals(name.Split('-')[0], StringComparison.OrdinalIgnoreCase))?.Code ?? "en";
    }

    /// <summary><paramref name="english"/> in the language shown.</summary>
    public static string Tr(string? english) => Directed(_current.Translate(english));

    /// <summary>A sentence with places ("{0} and {1}") in the language shown, the places filled with
    /// <paramref name="values"/> as they are: for values that must not be matched in the finished text (a list joined
    /// here, very short text), or that are translated already.</summary>
    public static string TrFormat(string english, params object?[] values) =>
        Directed(string.Format(CultureInfo.CurrentCulture, _current.Find(english) ?? english, values));

    /// <summary><paramref name="text"/> ready for a right-to-left language (unchanged in the others): arrows point the way
    /// it is read, and several numbers in a row ("84 · 78 · 85", "123 456") keep their order, which they would otherwise
    /// show reversed.</summary>
    public static string Directed(string text) => RightToLeft ? ForRightToLeft(text) : text;

    public static string ForRightToLeft(string text) => Figures().Replace(text.Replace('→', '←'), "\u200E$1");

    /// <summary>A number with its sign, or several with only spaces and a separator between them.</summary>
    [GeneratedRegex(@"\u200E?(?<![\d\p{L}])([+\-−]?\d[\d.,:]*(?: ?[/·×–-]? ?[+\-−]?\d[\d.,:]*)*)")]
    private static partial Regex Figures();

    /// <summary><paramref name="text"/> with a small first letter, for the middle of a sentence. German keeps its nouns'
    /// capitals.</summary>
    public static string Lower(string text) =>
        string.IsNullOrEmpty(text) || Language.Code == "de" ? text : text[..1].ToLower(Culture) + text[1..];

    /// <summary><paramref name="text"/> with a capital first letter, for the start of a sentence.</summary>
    public static string Upper(string text) =>
        string.IsNullOrEmpty(text) ? text : text[..1].ToUpper(Culture) + text[1..];

    /// <summary>The shown language's own rules for capitals (Turkish: i becomes İ).</summary>
    private static CultureInfo Culture => _current.Culture;
}
