using System.Globalization;
using System.IO;
using SoftCal.Languages;

namespace SoftCal.App.Services;

/// <summary>The language chosen in the menu, kept in language.txt; until one is chosen, Windows' own.</summary>
internal static class LanguageChoice
{
    private static string FilePath => Path.Combine(AppPaths.Root, "language.txt");

    /// <summary>The language to start in.</summary>
    public static string Load()
    {
        try
        {
            if (File.Exists(FilePath) && Texts.Languages.FirstOrDefault(l => l.Code == File.ReadAllText(FilePath).Trim()) is { } saved)
            {
                return saved.Code;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Windows' language, then.
        }

        return Texts.CodeFor(CultureInfo.CurrentUICulture);
    }

    /// <summary>Saves the choice; a choice that cannot be saved lasts until SoftCal closes.</summary>
    public static void Save(string code)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Root);
            File.WriteAllText(FilePath, code);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not remembered.
        }
    }
}
