using System.Text.RegularExpressions;
using AwesomeAssertions;
using SoftCal.Languages;

namespace SoftCal.Instruments.Simulated.Tests;

/// <summary>Sentences as SoftCal makes them, numbers and names filled in: the screen shows them in every language.</summary>
internal static partial class ShownTexts
{
    private static readonly Translation[] All = [.. Texts.Languages.Skip(1).Select(Translation.Load)];

    public static void ShouldBeTranslated(params string?[] texts)
    {
        foreach (var text in texts.Where(t => !string.IsNullOrEmpty(t)))
        {
            foreach (var language in All)
            {
                language.TryTranslate(text, out var shown).Should().BeTrue("\"{0}\" needs its {1} translation, not \"{2}\"", text, language.Language.Code, shown);
                EnglishWord().IsMatch(shown).Should().BeFalse("part of it is still in English in {0}: \"{1}\"", language.Language.Code, shown);
            }
        }
    }

    /// <summary>Words of English that none of the other languages uses.</summary>
    [GeneratedRegex(@"\b(the|and|of|with|is|than|its|less|more|greener|pinker|warmer|bluer|same|now|from)\b")]
    private static partial Regex EnglishWord();
}
