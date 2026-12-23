namespace SoftCal.Languages;

/// <summary>A language the apps can show.</summary>
/// <param name="Code">Its file's name in Languages\ ("fr", "zh-Hans"); "en" has no file, English being what the code holds.</param>
/// <param name="Name">Its own name for itself, as the language list shows it whatever the current language.</param>
public sealed record AppLanguage(string Code, string Name)
{
    public override string ToString() => Name;
}
