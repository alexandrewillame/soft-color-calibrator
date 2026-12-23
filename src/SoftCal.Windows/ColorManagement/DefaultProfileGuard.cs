using System.Runtime.InteropServices;
using SoftCal.Windows.Displays;
using SoftCal.Windows.Safety;

namespace SoftCal.Windows.ColorManagement;

/// <summary>The current user's default color profile of one display.</summary>
public interface IDefaultProfileDevice
{
    /// <summary>Stable key: the monitor device path, which survives reboots.</summary>
    string Key { get; }

    /// <summary>The default profile's file name; null when there is none.</summary>
    string? Default();

    /// <summary>Takes a profile off the display (its file stays). Throws when Windows refuses.</summary>
    void Remove(string profileName);

    /// <summary>Puts a profile on the display, as its default. Throws when Windows refuses.</summary>
    void MakeDefault(string profileName);
}

/// <summary>The real association, for the current user (no administrator rights).</summary>
public sealed class WindowsDefaultProfileDevice : IDefaultProfileDevice
{
    private readonly DisplayTarget _target;

    private WindowsDefaultProfileDevice(string key, DisplayTarget target)
    {
        Key = key;
        _target = target;
    }

    public string Key { get; }

    public static WindowsDefaultProfileDevice? For(DisplayMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        return monitor.MonitorDevicePath is { Length: > 0 } path && DisplayTarget.Of(monitor) is { } target
            ? new WindowsDefaultProfileDevice(path, target)
            : null;
    }

    /// <summary>Finds a connected display by its monitor device path.</summary>
    public static WindowsDefaultProfileDevice? Find(string monitorDevicePath) =>
        DisplayEnumerator.List()
            .Where(m => string.Equals(m.MonitorDevicePath, monitorDevicePath, StringComparison.OrdinalIgnoreCase))
            .Select(For)
            .FirstOrDefault(d => d is not null);

    public string? Default() => DisplayProfileAssociation.GetDefault(_target);

    public void Remove(string profileName) => DisplayProfileAssociation.Remove(_target, profileName);

    public void MakeDefault(string profileName) => DisplayProfileAssociation.Add(_target, profileName, setAsDefault: true);
}

/// <summary>
/// Takes the display's default profile off while measuring the display as it is without it: a hardware calibration
/// ('MHC2') is applied by Windows for as long as its profile is the default, and cannot be set to linear like the
/// graphics card's curves. The profile is journaled first and put back on <see cref="Restore"/>; after a crash the
/// guardian does it.
/// </summary>
public sealed class DefaultProfileGuard
{
    public const string JournalKind = "default-profile";

    private readonly IDefaultProfileDevice _device;
    private readonly StateJournal _journal;

    private DefaultProfileGuard(IDefaultProfileDevice device, StateJournal journal, DisplacedProfile original)
    {
        _device = device;
        _journal = journal;
        Original = original;
    }

    public DisplacedProfile Original { get; }

    /// <summary>Takes <paramref name="profileName"/>, the default now, off the display. When Windows refuses, nothing
    /// stays journaled and the error is thrown.</summary>
    public static DefaultProfileGuard TakeOff(IDefaultProfileDevice device, string profileName, StateJournal journal)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentException.ThrowIfNullOrWhiteSpace(profileName);
        ArgumentNullException.ThrowIfNull(journal);
        if (journal.Contains(JournalKind, device.Key))
        {
            throw new InvalidOperationException($"The color profile of {device.Key} from an earlier run is still journaled; put it back first.");
        }

        var guard = new DefaultProfileGuard(device, journal, new DisplacedProfile(profileName));
        journal.Save(JournalKind, device.Key, guard.Original);
        try
        {
            device.Remove(profileName);
        }
        catch
        {
            guard.Restore();
            throw;
        }

        return guard;
    }

    /// <summary>Puts the profile back; the journal entry is removed only once Windows reports it as the default.</summary>
    public RestoreResult Restore()
    {
        var result = DefaultProfileRestorer.Apply(_device, Original);
        if (result.Outcome == RestoreOutcome.Restored)
        {
            _journal.Remove(JournalKind, _device.Key);
        }

        return result;
    }
}

/// <summary>The default profile a measurement took off a display.</summary>
public sealed record DisplacedProfile(string FileName);

/// <summary>Puts journaled default profiles back (journal kind <see cref="DefaultProfileGuard.JournalKind"/>).</summary>
public sealed class DefaultProfileRestorer(Func<string, IDefaultProfileDevice?>? find = null) : IStateRestorer
{
    private readonly Func<string, IDefaultProfileDevice?> _find = find ?? WindowsDefaultProfileDevice.Find;

    public string Kind => DefaultProfileGuard.JournalKind;

    public RestoreResult Restore(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var original = StateJournal.Read<DisplacedProfile>(entry) ?? throw new InvalidDataException("Empty color profile journal entry.");
        var device = _find(entry.Key);
        return device is null
            ? RestoreResult.Deferred("display not connected; its color profile will be put back when it is")
            : Apply(device, original);
    }

    internal static RestoreResult Apply(IDefaultProfileDevice device, DisplacedProfile original)
    {
        bool IsDefault() => string.Equals(device.Default(), original.FileName, StringComparison.OrdinalIgnoreCase);
        try
        {
            if (!IsDefault())
            {
                device.MakeDefault(original.FileName);
            }
        }
        catch (Exception ex) when (ex is ExternalException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or NotImplementedException)
        {
            return RestoreResult.Failed($"Windows would not put {original.FileName} back: {ex.Message}");
        }

        return IsDefault()
            ? RestoreResult.Restored($"{original.FileName} is the display's default profile again")
            : RestoreResult.Failed($"Windows does not report {original.FileName} as the default");
    }
}
