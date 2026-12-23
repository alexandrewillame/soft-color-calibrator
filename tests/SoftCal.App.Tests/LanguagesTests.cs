using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using SoftCal.App.Services;
using SoftCal.Languages;
using Xunit;

namespace SoftCal.App.Tests;

/// <summary>The language files, against each other and against the texts the apps show.</summary>
public sealed partial class LanguagesTests
{
    private static readonly Translation[] All = [.. Texts.Languages.Skip(1).Select(Translation.Load)];

    public static TheoryData<string> Codes => [.. Texts.Languages.Skip(1).Select(l => l.Code)];

    private static Translation Language(string code) => All.Single(t => t.Language.Code == code);

    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_language_has_the_same_texts_with_the_same_places(string code)
    {
        var texts = Language(code).All;

        texts.Keys.Should().BeEquivalentTo(All[0].All.Keys);
        texts.Where(t => string.IsNullOrWhiteSpace(t.Value)).Should().BeEmpty();
        texts.Where(t => !Places(t.Key).SetEquals(Places(t.Value))).Should().BeEmpty("a translation shows what the English shows");
    }

    /// <summary>A text added to an app without its translations fails here, with the text to add to Languages\*.json.</summary>
    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_text_the_apps_show_is_translated(string code)
    {
        var language = Language(code);
        var shown = Files("src/SoftCal.App", "*.xaml").SelectMany(SourceTexts.OfXaml)
            .Concat(new[] { "src/SoftCal.App", "src/SoftCal.Phone", "src/SoftCal.Phone.iOS" }.SelectMany(f => Files(f, "*.cs")).SelectMany(SourceTexts.OfCode))
            .Concat(Checklist.Items.SelectMany(i => new[] { i.Before, i.BeforeHow, i.After, i.AfterHow, i.Settings?.Label }).OfType<string>())
            .Distinct().ToList();

        shown.Should().HaveCountGreaterThan(300, "the texts are found");
        shown.Where(text => !IsName(text) && language.Find(text) is null && !language.TryTranslate(PlaceHolder().Replace(text, "7"), out _))
            .Should().BeEmpty();
    }

    [Theory]
    [InlineData("fr-CA", "fr")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("zh-Hans-SG", "zh-Hans")]
    [InlineData("zh-TW", "en")]
    [InlineData("zh-Hant-HK", "en")]
    [InlineData("en-GB", "en")]
    [InlineData("ja-JP", "ja")]
    [InlineData("ar-EG", "ar")]
    [InlineData("nl-BE", "en")]
    public void The_first_start_takes_the_systems_language_when_softcal_has_it(string system, string expected)
    {
        Texts.CodeFor(system).Should().Be(expected);
        Texts.CodeFor(CultureInfo.GetCultureInfo(system)).Should().Be(expected);
    }

    /// <summary>Android and iOS choose the language themselves, from the languages the apps declare to them.</summary>
    [Fact]
    public void The_phone_apps_declare_every_language()
    {
        var codes = Texts.Languages.Select(l => l.Code).ToList();
        const string Android = "src/SoftCal.Phone/Resources";

        Files(Android, "language.xml").Select(f => Declared().Match(Read(f)).Groups[1].Value).Should().BeEquivalentTo(codes);
        Declared().Matches(Read(Android + "/xml/languages.xml")).Select(m => m.Groups[1].Value).Should().BeEquivalentTo(codes);
        var ios = Read("src/SoftCal.Phone.iOS/Info.plist");
        codes.Should().OnlyContain(code => ios.Contains($"<string>{code}</string>", StringComparison.Ordinal));
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(SourceTexts.Root, path));

    [GeneratedRegex("name=\"(?:language\">)?([A-Za-z-]+)[\"<]")]
    private static partial Regex Declared();

    [Theory]
    [InlineData("Lower Contrast to 55 (now 60): the brightest steps merge in red and green, so highlight detail is lost.", "Baissez Contraste à 55 (actuellement 60)", "rouge et vert")]
    [InlineData("Stopped: The phone did not answer. The phone closed the link.", "Arrêté\u00A0: Le téléphone n'a pas répondu.", "Le téléphone a fermé la liaison.")]
    [InlineData("Connected to Pixel and friends.", "Pixel and friends")]
    [InlineData("Something nobody translated.", "Something nobody translated.")]
    public void A_finished_sentence_finds_its_translation(string english, params string[] parts)
    {
        var shown = Language("fr").Translate(english);

        parts.Should().OnlyContain(part => shown.Contains(part), "it became \"{0}\"", shown);
    }

    /// <summary>Right to left, numbers in a row would show in reverse order: the mark before them keeps the order, and the
    /// phone's code must not be read backwards.</summary>
    [Theory]
    [InlineData("123 456", "\u200E123 456")]
    [InlineData("84 · 78 · 85", "\u200E84 · 78 · 85")]
    [InlineData("31 → 28", "\u200E31 ← \u200E28")]
    [InlineData("-0.02", "\u200E-0.02")]
    [InlineData("abc", "abc")]
    public void Right_to_left_keeps_numbers_in_order(string text, string expected)
    {
        Texts.ForRightToLeft(text).Should().Be(expected);
        Texts.ForRightToLeft(expected).Should().Be(expected, "a text can pass twice");
    }

    private static IEnumerable<string> Files(string folder, string pattern) =>
        Directory.EnumerateFiles(Path.Combine(SourceTexts.Root, folder), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains(@"\obj\", StringComparison.Ordinal) && !f.Contains(@"\bin\", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(SourceTexts.Root, f));

    /// <summary>The same in every language: SoftCal's name, R, G and B, and text that is only places.</summary>
    private static bool IsName(string text) =>
        text is "Soft Color" or "Calibrator" or "SoftCal Camera" or "R" or "G" or "B" || !PlaceHolder().Replace(text, string.Empty).Any(char.IsLetter);

    private static HashSet<string> Places(string text) => [.. PlaceHolder().Matches(text).Select(m => m.Value)];

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceHolder();
}
