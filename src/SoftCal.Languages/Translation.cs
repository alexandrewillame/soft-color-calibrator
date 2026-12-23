using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SoftCal.Languages;

/// <summary>One language's texts, and how a finished English text finds its translation (see <see cref="Texts"/>).</summary>
public sealed partial class Translation
{
    /// <summary>A key with places is matched in finished text only with this many letters of its own (or, when it starts
    /// with a word, <see cref="FewestAtStart"/>): "{0} and {1}" would match half of all sentences. Shorter ones are for
    /// <see cref="Texts.TrFormat"/>.</summary>
    public const int FewestLetters = 5;

    /// <summary>Enough for "Red {0}".</summary>
    public const int FewestAtStart = 3;

    /// <summary>What a place can hold: anything but the end of a sentence and the start of the next.</summary>
    private const string Place = @"((?:(?!\. [\p{Lu}'\u0022]).)*?)";

    /// <summary>What a place after a colon can hold ("Stopped: {0}"): a message of several sentences too.</summary>
    private const string Message = "(.*?)";

    private readonly Dictionary<string, string> _texts;
    private readonly Lazy<List<Template>> _templates;

    private Translation(AppLanguage language, Dictionary<string, string> texts)
    {
        Language = language;
        _texts = texts;
        _templates = new(() =>
        [
            .. texts.Keys.Where(IsTemplate).OrderByDescending(Letters).ThenBy(k => k, StringComparer.Ordinal).Select(k => new Template(k, texts[k])),
        ]);
        Culture = CultureInfo.InvariantCulture;
        try
        {
            Culture = CultureInfo.GetCultureInfo(language.Code);
        }
        catch (CultureNotFoundException)
        {
            // A system without that culture's data: plain rules for capitals.
        }
    }

    public static Translation English { get; } = new(new AppLanguage("en", "English"), []);

    public AppLanguage Language { get; }

    public CultureInfo Culture { get; }

    /// <summary>English text to translation, as in the language's file.</summary>
    public IReadOnlyDictionary<string, string> All => _texts;

    /// <summary>Reads a language's file.</summary>
    public static Translation Load(AppLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        if (language.Code == "en")
        {
            return English;
        }

        using var stream = typeof(Translation).Assembly.GetManifestResourceStream(language.Code + ".json")
            ?? throw new InvalidOperationException($"There is no {language.Code}.json among the languages.");
        using var document = JsonDocument.Parse(stream);
        return new Translation(language, document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? string.Empty, StringComparer.Ordinal));
    }

    /// <summary>The translation of exactly <paramref name="english"/> (a key, places included), or null.</summary>
    public string? Find(string english) => _texts.GetValueOrDefault(english);

    public string Translate(string? english) => TryTranslate(english, out var translated) ? translated : english ?? string.Empty;

    /// <summary>True when all of <paramref name="english"/> has a translation; <paramref name="translated"/> then holds it,
    /// and otherwise as much of it as has one, the rest in English.</summary>
    public bool TryTranslate(string? english, out string translated)
    {
        translated = english ?? string.Empty;
        if (_texts.Count == 0 || string.IsNullOrWhiteSpace(english))
        {
            return true;
        }

        if (english.Contains('\n', StringComparison.Ordinal))
        {
            var known = true;
            var lines = english.Split('\n').Select(line =>
            {
                var end = line.EndsWith('\r') ? "\r" : string.Empty;
                known &= TryTranslate(line[..^end.Length], out var one);
                return one + end;
            }).ToList();
            translated = string.Join('\n', lines);
            return known;
        }

        if (Whole(english) is { } whole)
        {
            translated = whole;
            return true;
        }

        // Several sentences: the longest runs of them that are known.
        var sentences = SentenceEnd().Split(english);
        if (sentences.Length == 1)
        {
            return false;
        }

        var (complete, result) = (true, new List<string>());
        for (var start = 0; start < sentences.Length;)
        {
            var length = sentences.Length - start;
            string? found = null;
            for (; length > 0 && found is null; length--)
            {
                found = Whole(string.Join(' ', sentences.Skip(start).Take(length)));
            }

            complete &= found is not null;
            result.Add(found ?? sentences[start]);
            start += found is null ? 1 : length + 1;
        }

        translated = string.Join(' ', result);
        return complete;
    }

    private string? Whole(string english)
    {
        if (_texts.TryGetValue(english, out var exact))
        {
            return exact;
        }

        foreach (var template in _templates.Value)
        {
            if (template.Match(english) is { } values)
            {
                return string.Format(CultureInfo.InvariantCulture, template.Translation, [.. values.Select(Value)]);
            }
        }

        return null;
    }

    /// <summary>What stands in a place: a known text, a list of them ("red and green", "Brightness 40, Contrast 50"), or
    /// what it was (a name, a number).</summary>
    private string Value(string english)
    {
        if (TryTranslate(english, out var translated))
        {
            return translated;
        }

        var parts = ListSeparator().Split(english);
        if (parts.Length == 1)
        {
            return translated;
        }

        // Odd ones are the separators. A list only when all its items are known: a name can hold a comma or "and" too.
        var list = string.Empty;
        for (var i = 0; i < parts.Length; i += 2)
        {
            if (!TryTranslate(parts[i], out var item) && parts[i].Any(char.IsLetter))
            {
                return translated;
            }

            list = i == 0 ? item
                : parts[i - 1].Contains("and", StringComparison.Ordinal) ? string.Format(CultureInfo.InvariantCulture, Find("{0} and {1}") ?? "{0} and {1}", list, item)
                : list + parts[i - 1] + item;
        }

        return list;
    }

    private static bool IsTemplate(string key) =>
        PlaceHolder().IsMatch(key) && Letters(key) >= (char.IsLetter(key[0]) ? FewestAtStart : FewestLetters);

    private static int Letters(string key) => PlaceHolder().Replace(key, string.Empty).Count(char.IsLetter);

    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex PlaceHolder();

    /// <summary>Between two sentences: a space after a full stop (or ! or ?), before a capital or a quote.</summary>
    [GeneratedRegex(@"(?<=[.!?]) (?=[\p{Lu}'\u0022])")]
    private static partial Regex SentenceEnd();

    /// <summary>Between two items of a list.</summary>
    [GeneratedRegex("(, and |, | and |; )")]
    private static partial Regex ListSeparator();

    /// <summary>A key with places, and its translation.</summary>
    private sealed class Template
    {
        private readonly string[] _pieces;
        private readonly int[] _order;
        private readonly Lazy<Regex> _pattern;

        public Template(string key, string translation)
        {
            Translation = translation;
            _order = [.. PlaceHolder().Matches(key).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))];

            // The text around the places: Split also returns the places' numbers, every second one.
            _pieces = [.. PlaceHolder().Split(key).Where((_, i) => i % 2 == 0)];
            _pattern = new(() => new Regex(
                "^" + string.Concat(_pieces.Select((piece, i) => Regex.Escape(piece) + (i == _pieces.Length - 1 ? "$" : piece.EndsWith(": ", StringComparison.Ordinal) ? Message : Place))),
                RegexOptions.CultureInvariant));
        }

        public string Translation { get; }

        /// <summary>What stands in each place of <paramref name="text"/>, or null when it is another text. Most are told
        /// apart by their fixed pieces, without the pattern: there are hundreds of keys.</summary>
        public string[]? Match(string text)
        {
            if (!text.StartsWith(_pieces[0], StringComparison.Ordinal) || !text.EndsWith(_pieces[^1], StringComparison.Ordinal)
                || !_pieces.All(p => text.Contains(p, StringComparison.Ordinal)) || _pattern.Value.Match(text) is not { Success: true } match)
            {
                return null;
            }

            var values = new string[_order.Max() + 1];
            Array.Fill(values, string.Empty);
            for (var i = 0; i < _order.Length; i++)
            {
                values[_order[i]] = match.Groups[i + 1].Value;
            }

            return values;
        }
    }
}
