using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SoftCal.Windows.Safety;

/// <summary>
/// One journaled change: what was there before, so it can be put back after a crash. The owner's start time tells a
/// dead owner from a new process that reused its id; entries written before it was recorded carry no start time.
/// </summary>
public sealed record JournalEntry(
    string Kind,
    string Key,
    int OwnerProcessId,
    DateTimeOffset CreatedUtc,
    JsonElement Original,
    DateTimeOffset? OwnerStartTimeUtc = null)
{
    [JsonIgnore]
    public ProcessIdentity Owner => new(OwnerProcessId, OwnerStartTimeUtc);
}

/// <summary>
/// The state journal: every reversible change is written here before it is applied, and removed once it has been
/// undone. Entries left behind mean a run died; a guardian process (or the next launch) restores them. One file per
/// entry, written atomically, culture-invariant JSON. Another process may hold an entry's file open for a moment (an
/// antivirus, a second SoftCal, the guardian): every access waits for it a little before giving up.
/// </summary>
public sealed class StateJournal
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>How long an entry's file in use by another process is waited for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(1);

    private readonly ProcessIdentity _owner;

    /// <param name="directory">Where the entries live.</param>
    /// <param name="owner">The process that owns new entries; the current process by default.</param>
    public StateJournal(string directory, ProcessIdentity? owner = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        DirectoryPath = directory;
        _owner = owner ?? ProcessIdentity.Current;
    }

    /// <summary>%LOCALAPPDATA%\SoftColorCalibrator\journal</summary>
    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoftColorCalibrator", "journal");

    public string DirectoryPath { get; }

    public void Save<T>(string kind, string key, T original)
    {
        Directory.CreateDirectory(DirectoryPath);
        var entry = new JournalEntry(
            kind,
            key,
            _owner.Id,
            DateTimeOffset.UtcNow,
            JsonSerializer.SerializeToElement(original, JsonOptions),
            _owner.StartTimeUtc);
        var path = PathFor(kind, key);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(entry, JsonOptions), new UTF8Encoding(false));
        if (Try(() => File.Move(temp, path, overwrite: true), Stopwatch.StartNew()) is { } error)
        {
            error.Throw();
        }
    }

    public bool Contains(string kind, string key) => File.Exists(PathFor(kind, key));

    /// <summary>Removes an entry (no-op when there is none). Throws when its file stays in use.</summary>
    public void Remove(string kind, string key) => Delete(PathFor(kind, key))?.Throw();

    /// <summary>Removes an entry; false when its file stays in use, so the entry is still there.</summary>
    public bool TryRemove(string kind, string key) => Delete(PathFor(kind, key)) is null;

    /// <summary>Removes exactly this entry: one that a new run has written in its place since is left alone. False when
    /// the file stays in use, so the entry is still there.</summary>
    public bool TryRemove(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var path = PathFor(entry.Kind, entry.Key);
        if (!TryLoad(path, Stopwatch.StartNew(), out var now))
        {
            return false;
        }

        return now is null || now.Owner != entry.Owner || now.CreatedUtc != entry.CreatedUtc || Delete(path) is null;
    }

    public IReadOnlyList<JournalEntry> Pending(string? kind = null) => Pending(kind, out _);

    /// <param name="kind">Only the entries of this kind; all by default.</param>
    /// <param name="complete">False when an entry's file stayed in use and could not be read: it is not in the list.</param>
    internal IReadOnlyList<JournalEntry> Pending(string? kind, out bool complete)
    {
        complete = true;
        if (!Directory.Exists(DirectoryPath))
        {
            return [];
        }

        var entries = new List<JournalEntry>();
        var waiting = Stopwatch.StartNew();
        foreach (var file in Directory.EnumerateFiles(DirectoryPath, "*.json"))
        {
            if (!TryLoad(file, waiting, out var entry))
            {
                complete = false;
            }
            else if (entry is not null && (kind is null || entry.Kind == kind))
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    public static T? Read<T>(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Original.Deserialize<T>(JsonOptions);
    }

    private static ExceptionDispatchInfo? Delete(string path) => Try(() => File.Delete(path), Stopwatch.StartNew());

    /// <summary>Reads one entry; <paramref name="entry"/> is null when there is none (any more) or it is not one.
    /// False when the file stays in use. Its owner can still remove or replace it while it is being read here.</summary>
    private static bool TryLoad(string path, Stopwatch waiting, out JournalEntry? entry)
    {
        JournalEntry? loaded = null;
        var error = Try(
            () =>
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                try
                {
                    loaded = JsonSerializer.Deserialize<JournalEntry>(file, JsonOptions);
                }
                catch (JsonException)
                {
                    // A torn write leaves a .tmp file, never a partial .json; skip anything unreadable.
                }
            },
            waiting);
        entry = loaded;
        return error is null;
    }

    /// <summary>Does something to an entry's file, again and again while another process keeps it from working, until
    /// <see cref="Patience"/> has passed on <paramref name="waiting"/>. Returns the last error, or null when done; a
    /// file that is gone counts as done.</summary>
    private static ExceptionDispatchInfo? Try(Action access, Stopwatch waiting)
    {
        while (true)
        {
            try
            {
                access();
                return null;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (waiting.Elapsed >= Patience)
                {
                    return ExceptionDispatchInfo.Capture(ex);
                }
            }

            Thread.Sleep(25);
        }
    }

    private string PathFor(string kind, string key)
    {
        var safe = new string([.. key.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_')]);
        return Path.Combine(DirectoryPath, $"{kind}-{safe}.json");
    }
}
