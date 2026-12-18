using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Amberline.Host;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 18 December 2026): "stay signed in" for the friends' AIR clients. The 1.52 client has a
/// partner login: started with two or more plain arguments, BaseShell.bootstrap joins them into riotApplication.partnerCredentials,
/// LoginView hides its form and posts that text to the login queue as the payload (LoginView.getAuthCredentials), then logs in over RTMP
/// with the queue's ticket and user name (LoginController.onAuthSuccess, loginWithSuppliedCredentials). The player tool starts AIR with
/// <see cref="Scheme"/> and the token issued here, so the queue reads <c>amber-stay &lt;token&gt;</c> (<see cref="TokenOf"/>).
/// A token is issued after a login with the password (<see cref="AirRemoteTunnel.MapSignIn"/>), has no expiry (owner's choice), and stops
/// working when the account's password changes (each entry keeps a digest of the salt and password hash it was issued under) or the login
/// is removed. The player tool's "switch account" shortcut forgets it. Only SHA-256 digests of tokens are stored.
/// </summary>
public sealed class StaySignedIn
{
    /// <summary>The first launch argument; the queue payload is this, a space and the token.</summary>
    public const string Scheme = "amber-stay";

    /// <summary>One account may stay signed in on this many PCs; a new one replaces the oldest.</summary>
    public const int PerAccount = 10;

    public sealed record Entry(long AccountId, string TokenHash, string PasswordStamp, DateTimeOffset Issued);

    private readonly string _path;
    private readonly TimeProvider _clock;
    private readonly object _gate = new();
    private readonly List<Entry> _entries;

    public StaySignedIn(string directory, TimeProvider? clock = null)
    {
        _path = Path.Combine(directory, "stay-signed-in.json");
        _clock = clock ?? TimeProvider.System;
        _entries = File.Exists(_path) ? JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(_path), HostFiles.Json) ?? [] : [];
    }

    /// <summary>The token of a queue payload <c>amber-stay &lt;64 hex&gt;</c>, or null for anything else (a password login included).</summary>
    public static string? TokenOf(string payload) =>
        payload.Length == Scheme.Length + 65 && payload.StartsWith(Scheme + " ", StringComparison.Ordinal) && IsToken(payload[(Scheme.Length + 1)..])
            ? payload[(Scheme.Length + 1)..] : null;

    public static bool IsToken(string? token) => token is { Length: 64 } && token.All(char.IsAsciiHexDigit);

    /// <summary>A new token for the account, on top of its others (the oldest goes past <see cref="PerAccount"/>). The raw token leaves only here.</summary>
    public string Issue(PlatformAccount account)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        lock (_gate)
        {
            var mine = _entries.Where(e => e.AccountId == account.Id).OrderBy(e => e.Issued).ToList();
            foreach (var old in mine.Take(Math.Max(0, mine.Count - (PerAccount - 1)))) _entries.Remove(old);
            _entries.Add(new Entry(account.Id, HostFiles.Hash(token), Stamp(account), _clock.GetUtcNow()));
            HostFiles.Write(_path, _entries);
        }
        return token;
    }

    /// <summary>
    /// The account whose token this is, when its password is still the one the token was issued under and the login is not removed;
    /// else null. Digests are compared in constant time.
    /// </summary>
    public PlatformAccount? AccountFor(string token, Func<long, PlatformAccount?> find)
    {
        if (!IsToken(token)) return null;
        var digest = Encoding.ASCII.GetBytes(HostFiles.Hash(token));
        Entry? match = null;
        lock (_gate)
            foreach (var entry in _entries)
                if (CryptographicOperations.FixedTimeEquals(digest, Encoding.ASCII.GetBytes(entry.TokenHash))) match = entry;
        // Asked outside the lock: the account store has its own.
        return match is not null && find(match.AccountId) is { AccessRemovedAt: null } account && Stamp(account) == match.PasswordStamp ? account : null;
    }

    /// <summary>Ends this one token (the "switch account" shortcut). Unknown tokens are ignored; the answer never says which it was.</summary>
    public void Forget(string token)
    {
        if (!IsToken(token)) return;
        var hash = HostFiles.Hash(token);
        lock (_gate)
            if (_entries.RemoveAll(e => e.TokenHash == hash) > 0) HostFiles.Write(_path, _entries);
    }

    /// <summary>The password the token was issued under, as a digest of the stored salt and hash: a new password gives another.</summary>
    private static string Stamp(PlatformAccount account) => HostFiles.Hash(account.Salt + ":" + account.PasswordHash);
}
