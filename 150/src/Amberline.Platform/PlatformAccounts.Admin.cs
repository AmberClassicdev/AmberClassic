using Amberline.Host;

namespace Amberline.Platform;

/// <summary>What <see cref="PlatformGames.WhileFree"/> found: the change was made, or the login is in a queue, a lobby or a game.</summary>
public enum FreeOutcome { Done, InGame }

/// <summary>
/// NOT RETAIL, 1.0.0.150 line: what the host changes on a login from its page (<see cref="HostUserPage"/>); retail's was Riot's player support.
/// Each change is one save of the store, under its lock, and throws in plain words when the store's rules refuse it.
/// </summary>
public sealed partial class PlatformAccounts
{
    /// <summary>
    /// A new username and summoner name for the login, which keeps its id, password, friends, results and purchases. The rules are a new login's
    /// (<see cref="Refusals"/>); its own names never count as taken. A result is checked against the names of the match's roster
    /// (<see cref="RecordResult"/>), so the caller renames only a login no lobby or match holds (<see cref="PlatformGames.WhileFree"/>).
    /// </summary>
    public PlatformAccount Rename(long accountId, string username, string summoner)
    {
        var refused = Refusals(username, new string('x', 10), summoner);
        if ((refused.Username ?? refused.Summoner) is { } message) throw new ArgumentException(message);
        username = username.Trim().ToLowerInvariant();
        summoner = summoner.Trim();
        lock (_gate)
        {
            var account = RequireAccount(accountId);
            if (Taken(_state.Accounts.Where(a => a.Id != accountId), username, summoner))
                throw new ArgumentException("Username or summoner name is already taken.");
            return Replace(account with { Username = username, Summoner = summoner, Loadout = account.Loadout with { Name = summoner } });
        }
    }

    /// <summary>Whether a match that <paramref name="running"/> says still runs names the login and has no result yet (<see cref="Delete"/>'s rule).</summary>
    public bool InMatch(long accountId, Func<Guid, bool> running)
    {
        lock (_gate) return PendingMatches(accountId).Any(running);
    }

    /// <summary>Takes IP and RP from the login; refused when it has less than that, so a balance never goes below 0.</summary>
    public PlatformAccount TakeCurrency(long accountId, long ip, long rp)
    {
        if (ip < 0 || rp < 0) throw new ArgumentOutOfRangeException(nameof(ip), "The amount to take is negative.");
        lock (_gate)
        {
            var account = RequireAccount(accountId);
            var data = account.Economy is null ? PlatformEconomy.LegacyData() : PlatformEconomy.Copy(account.Economy);
            if (data.Ip < ip || data.Rp < rp) throw new InvalidOperationException("They have less than that.");
            return ip == 0 && rp == 0 ? account : Replace(account with { Economy = data with { Ip = data.Ip - ip, Rp = data.Rp - rp } });
        }
    }

    /// <summary>
    /// Raises the login to <paramref name="level"/> with no experience in it yet. Never down: the runes, masteries and spells a login has saved
    /// may need the level it has.
    /// </summary>
    public PlatformAccount RaiseLevel(long accountId, int level)
    {
        lock (_gate)
        {
            var account = RequireAccount(accountId);
            var data = account.Economy is null ? PlatformEconomy.LegacyData() : PlatformEconomy.Copy(account.Economy);
            if (level is < 1 or > 30 || level <= data.Level) throw new ArgumentException($"Choose a level from {data.Level + 1} to 30.");
            return Replace(account with { Economy = data with { Level = level, Experience = 0 }, Loadout = account.Loadout with { SummonerLevel = level } });
        }
    }

    /// <summary>Every champion, skin and regular rune, and every rune page (<see cref="Completed"/>), as a login that started unlocked; the level stays.</summary>
    public PlatformAccount UnlockEverything(long accountId)
    {
        lock (_gate)
        {
            var account = RequireAccount(accountId);
            if (account.Economy is not { AllUnlocked: false } data) throw new InvalidOperationException("They already have everything.");
            return Completed(Replace(account with { Economy = PlatformEconomy.Copy(data) with { AllUnlocked = true } }))!;
        }
    }

    /// <summary>
    /// Gives a champion or a skin (a store product: <c>champion:1</c>, <c>skin:1001</c>) without a price. Refused as a purchase is: owned already,
    /// a skin without its champion, a champion or the skins turned off on this server.
    /// </summary>
    public (PlatformAccount Account, PlatformStoreItem Item) GiveContent(long accountId, string? itemId)
    {
        if (!StoreCatalog.TryGetKnown(itemId, out var item) || item.Kind is not ("CHAMPION" or "CHAMPION_SKIN"))
            throw new ArgumentException("Choose a champion or a skin.");
        lock (_gate)
        {
            var account = RequireAccount(accountId);
            var skin = item.Kind == "CHAMPION_SKIN";
            if (skin && Controls.PaidContentOff) throw new ArgumentException("Skins are turned off on this server.");
            if (!skin && !Controls.IsEnabled(item.ChampionId)) throw new ArgumentException(ChampionOff);
            if (account.Economy is not { AllUnlocked: false } economy) throw new InvalidOperationException("They already have everything.");
            var data = PlatformEconomy.Copy(economy);
            var owned = (skin ? data.OwnedSkins : data.OwnedChampions) ?? [];
            if (owned.Contains(item.ContentId)) throw new InvalidOperationException($"They already have {item.Name}.");
            if (skin && data.OwnedChampions?.Contains(item.ChampionId) != true) throw new InvalidOperationException("Give them the champion first.");
            data = skin ? data with { OwnedSkins = [.. owned, item.ContentId] } : data with { OwnedChampions = [.. owned, item.ContentId] };
            return (Replace(account with { Economy = data }), item);
        }
    }

    /// <summary>Saves the login in place of the one with its id. Under the lock.</summary>
    private PlatformAccount Replace(PlatformAccount account)
    {
        Save(_state with { Accounts = [.. _state.Accounts.Select(a => a.Id == account.Id ? account : a)] });
        return account;
    }
}
