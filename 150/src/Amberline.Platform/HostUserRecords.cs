using System.Text.Json;
using System.Text.Json.Serialization;
using Amberline.Host;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL, 1.0.0.150 line: what the host keeps about a login beside the account store, in <see cref="FileName"/>: a private note and a
/// suspension with an end. In a file of its own, so accounts.json stays as an older build reads it. A suspended login keeps its password and
/// is let in again by itself once the time is over (<see cref="PlatformAccounts.Suspended"/> asks <see cref="IsSuspended"/>).
/// </summary>
public sealed class HostUserRecords
{
    public const string FileName = "user-records.json";
    public const int MaxNote = 500;

    public sealed record Entry(
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? SuspendedUntil = null);

    private readonly object _gate = new();
    private readonly string _path;
    private readonly TimeProvider _clock;
    private Dictionary<long, Entry> _entries = [];

    /// <summary>A file that cannot be read stops the start, as a damaged account store does: going on would let every suspended login in.</summary>
    public HostUserRecords(string directory, TimeProvider? clock = null)
    {
        _path = Path.Combine(directory, FileName);
        _clock = clock ?? TimeProvider.System;
        if (!File.Exists(_path)) return;
        try { _entries = JsonSerializer.Deserialize<Dictionary<long, Entry>>(File.ReadAllText(_path), HostFiles.Json) ?? []; }
        catch (JsonException ex) { throw new InvalidDataException($"Cannot read '{_path}': {ex.Message}", ex); }
    }

    public string? Note(long accountId)
    {
        lock (_gate) return _entries.GetValueOrDefault(accountId)?.Note;
    }

    /// <summary>When the login's suspension ends, or null when it is not suspended now.</summary>
    public DateTimeOffset? SuspendedUntil(long accountId)
    {
        lock (_gate) return _entries.GetValueOrDefault(accountId)?.SuspendedUntil is { } until && until > _clock.GetUtcNow() ? until : null;
    }

    public bool IsSuspended(long accountId) => SuspendedUntil(accountId) is not null;

    /// <summary>Blank removes the note.</summary>
    public void SetNote(long accountId, string? note)
    {
        note = note?.ReplaceLineEndings("\n").Trim();
        if (note?.Length > MaxNote || note?.Any(c => char.IsControl(c) && c != '\n') == true)
            throw new ArgumentException($"A note has at most {MaxNote} characters.");
        Change(accountId, entry => entry with { Note = string.IsNullOrEmpty(note) ? null : note });
    }

    public DateTimeOffset Suspend(long accountId, TimeSpan time)
    {
        var until = _clock.GetUtcNow() + time;
        Change(accountId, entry => entry with { SuspendedUntil = until });
        return until;
    }

    public void EndSuspension(long accountId) => Change(accountId, entry => entry with { SuspendedUntil = null });

    /// <summary>A deleted login's note and suspension go with it.</summary>
    public void Forget(long accountId) => Change(accountId, _ => new Entry());

    /// <summary>The file is written first, so a change that cannot be saved is not made.</summary>
    private void Change(long accountId, Func<Entry, Entry> change)
    {
        lock (_gate)
        {
            var before = _entries.GetValueOrDefault(accountId) ?? new Entry();
            var after = change(before);
            if (after == before) return;
            var next = new Dictionary<long, Entry>(_entries);
            if (after == new Entry()) next.Remove(accountId);
            else next[accountId] = after;
            HostFiles.Write(_path, next);
            _entries = next;
        }
    }
}
