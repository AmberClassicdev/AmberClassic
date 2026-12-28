using System.Text.Json;
using System.Text.Json.Nodes;
using RtmpSharp.IO;

namespace Amberline.Platform;

/// <summary>
/// 1.0.0.150 line: Honor, the client's "kudos" (lib/ClientLibKudos in AIR 1.70). Retail turned it on on 1 October 2012, before patch
/// 1.0.0.150 (<see cref="AirLine.KudosEnabled"/>). What the client asks and reads:
/// <list type="bullet">
/// <item>Every call is <c>clientFacadeService.callKudos</c> with one JSON string (KudosServicePlatform.invokeService), answered with a
/// LcdsResponseString whose <c>value</c> is JSON. Commands: <c>GIVE</c> (giverId, receiverId, gameId, kudosType), <c>TOTALS</c>
/// (summonerId) and <c>POP_PENDING_KUDOS_COUNTS</c>.</item>
/// <item>The four kinds are KudosType 1 Friendly, 2 Helpful, 3 Teamwork (a teammate: KudosDialogFriendlyTeam) and 4 Honorable Opponent
/// (an opponent: KudosDialogEnemy).</item>
/// <item>TOTALS answers <c>{"totals":[…]}</c>, read by kind (KudosTotals.getTotal: <c>totals[kind]</c>, "-" past its end), so index 0 is
/// unused. The profile shows the four (KudosProfilePanelEnabled.setKudosTotals).</item>
/// <item>The pending counts (<c>{"pendingCounts":[…]}</c>, same indexes) are the honor received since last shown: the login packet's
/// pendingKudosDTO and the end of game's POP call show them in a context alert (KudosContextAlertCommandEnabled: five entries, any of 1–4
/// above 0), then they are cleared.</item>
/// <item>GIVE's answer is read only for <c>returnCode</c> "JUST_RAN_OUT", which shows "out of honor" and turns off the other Honor
/// buttons of that screen (KudosServicePlatform.onGiveKudoSuccess).</item>
/// </list>
/// NOT RETAIL / Reconstruction, no source found: how many honors a player could give (per game or per day) and when retail answered
/// JUST_RAN_OUT, so no budget runs out here; the thresholds of the crests (<see cref="Badges"/>), so none is earned by play and the host
/// gives them by name; GIVE's answer other than JUST_RAN_OUT, sent as "SUCCESS". One honor per giver, receiver and game, for players of that game only, a teammate with kinds 1–3 and an opponent
/// with kind 4, as the client's two dialogs offer them. The store is one JSON file beside the accounts (kudos.json), or memory only.
/// </summary>
public sealed class PlatformKudos
{
    public const int Friendly = 1, Helpful = 2, Teamwork = 3, Honorable = 4;

    public sealed record Entry(int[] Totals, int[] Pending);
    private sealed record State(Dictionary<long, Entry> Summoners, HashSet<string> Given)
    {
        /// <summary>The crests each summoner was already congratulated for (<see cref="PendingBadges"/>).</summary>
        public Dictionary<long, int> BadgesShown { get; init; } = [];
    }

    /// <summary>The crests given by the host, beside the accounts: summoner name to crest names, e.g. <c>{"Name": ["HonorableOpponent"]}</c>.</summary>
    public const string BadgesFile = "honor-badges.json";

    private readonly object _gate = new();
    private readonly string? _path;
    private readonly State _state;
    private readonly string? _badgesPath;
    private DateTime _badgesRead;
    private Dictionary<string, int> _badges = new(StringComparer.OrdinalIgnoreCase);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public PlatformKudos(string? directory = null)
    {
        if (directory is null) { _state = new([], []); return; }
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "kudos.json");
        _badgesPath = Path.Combine(directory, BadgesFile);
        _state = File.Exists(_path)
            ? JsonSerializer.Deserialize<State>(File.ReadAllText(_path), Json) ?? new([], [])
            : new([], []);
    }

    /// <summary>The honor <paramref name="summonerId"/> has received, indexed by kind (index 0 unused, always 0).</summary>
    public int[] Totals(long summonerId)
    {
        lock (_gate) return _state.Summoners.TryGetValue(summonerId, out var entry) ? [.. entry.Totals] : new int[5];
    }

    /// <summary>The honor received since last shown, then cleared; null when there is none.</summary>
    public int[]? PopPending(long summonerId)
    {
        lock (_gate)
        {
            if (!_state.Summoners.TryGetValue(summonerId, out var entry) || entry.Pending.All(count => count == 0)) return null;
            var pending = entry.Pending.ToArray();
            _state.Summoners[summonerId] = entry with { Pending = new int[5] };
            Persist();
            return pending;
        }
    }

    /// <summary>
    /// The crests <paramref name="account"/> wears in champion select: GameParticipant.badges, one bit each. The client shows the first set
    /// bit of leader, mentor, teammate (its own team or a spectator only) and honorable opponent (both teams), over the summoner's icon.
    /// <see cref="BadgesFile"/> is read again when it changes; one that cannot be read keeps the crests of the last good one.
    /// </summary>
    public int Badges(PlatformAccount account)
    {
        lock (_gate)
        {
            ReadBadges();
            return _badges.GetValueOrDefault(account.Summoner);
        }
    }

    /// <summary>The login packet's pendingBadges: the crests given since the last login, which the client congratulates for once.</summary>
    public int PendingBadges(PlatformAccount account)
    {
        lock (_gate)
        {
            var worn = Badges(account);
            var shown = _state.BadgesShown.GetValueOrDefault(account.SummonerId);
            if (worn == shown) return 0;
            _state.BadgesShown[account.SummonerId] = worn;
            Persist();
            return worn & ~shown;
        }
    }

    /// <summary>One crest: its name in <see cref="BadgesFile"/>, the name the pages show, and the bit AIR 1.70 reads
    /// (KudosChampSelectBadgeRendererEnabled.displayAppropriateBadge, KudosBadgeDialogCommandEnabled).</summary>
    public sealed record Crest(string Id, string Name, int Bit);
    /// <summary>The four crests, in the order the client looks for the one it shows.</summary>
    public static readonly IReadOnlyList<Crest> Crests =
    [
        new("GreatLeader", "Great Leader", 1 << 0), new("GreatMentor", "Great Mentor", 1 << 1),
        new("GreatTeammate", "Great Teammate", 1 << 2), new("HonorableOpponent", "Honorable Opponent", 1 << 3),
    ];

    /// <summary>
    /// Gives or takes back one crest from the host's page. <see cref="BadgesFile"/> stays the one place crests are kept: it is read, changed and
    /// written, so what the host wrote there by hand stays. A file that cannot be read is refused rather than written over.
    /// </summary>
    public void SetBadge(string summoner, string crest, bool worn)
    {
        var known = Crests.FirstOrDefault(c => c.Id == crest) ?? throw new ArgumentException("Choose one of the four ribbons.");
        ChangeBadges(badges => badges[summoner] = worn ? badges.GetValueOrDefault(summoner) | known.Bit : badges.GetValueOrDefault(summoner) & ~known.Bit);
    }

    /// <summary>The file names summoners, so a renamed login's crests move to its new name; null (a deleted login) drops them, or the next owner of the name would wear them.</summary>
    public void MoveBadges(string summoner, string? renamed) => ChangeBadges(badges =>
    {
        if (badges.Remove(summoner, out var bits) && renamed is not null) badges[renamed] = bits;
    });

    /// <summary>Throws, in plain words, when <see cref="BadgesFile"/> cannot be read (nothing is changed).</summary>
    public void CheckBadges() => ChangeBadges(_ => { });

    private void ChangeBadges(Action<Dictionary<string, int>> change)
    {
        lock (_gate)
        {
            Dictionary<string, int> before;
            try { before = _badgesPath is null ? _badges : BadgesIn(_badgesPath); }
            catch (JsonException error) { throw new InvalidOperationException($"{BadgesFile} cannot be read, so nothing was changed: {error.Message}"); }
            var after = new Dictionary<string, int>(before, StringComparer.OrdinalIgnoreCase);
            change(after);
            foreach (var none in after.Where(pair => pair.Value == 0).Select(pair => pair.Key).ToArray()) after.Remove(none);
            if (_badgesPath is not null && (after.Count != before.Count || after.Any(pair => before.GetValueOrDefault(pair.Key) != pair.Value)))
            {
                var temporary = _badgesPath + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(after.ToDictionary(pair => pair.Key,
                    pair => Crests.Where(c => (pair.Value & c.Bit) != 0).Select(c => c.Id).ToArray()), Json));
                File.Move(temporary, _badgesPath, overwrite: true);
                _badgesRead = File.GetLastWriteTimeUtc(_badgesPath);
            }
            _badges = after;
        }
    }

    /// <summary>The file's crests by summoner name; none without a file. <see cref="JsonException"/>: it is damaged or names an unknown crest.</summary>
    private static Dictionary<string, int> BadgesIn(string path)
    {
        var given = File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(path)) ?? [] : [];
        var badges = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (summoner, names) in given)
            badges[summoner] = names.Aggregate(0, (bits, name) => bits |
                (Crests.FirstOrDefault(crest => crest.Id.Equals(name, StringComparison.OrdinalIgnoreCase))?.Bit
                    ?? throw new JsonException($"unknown crest \"{name}\" (known: {string.Join(", ", Crests.Select(crest => crest.Id))})")));
        return badges;
    }

    private void ReadBadges()
    {
        if (_badgesPath is null) return;
        // A missing file has a fixed date of its own (1601), so its removal is a change too.
        var written = File.GetLastWriteTimeUtc(_badgesPath);
        if (written == _badgesRead) return;
        _badgesRead = written;
        try
        {
            _badges = BadgesIn(_badgesPath);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"WARNING: {_badgesPath} was not read, the Honor crests stay as they were: {error.Message}");
        }
    }

    /// <summary>
    /// Records one honor. <paramref name="sameTeam"/> is whether the two players were teammates in that game, or null when they did not both
    /// play it. Refused: oneself, a player not in the game, a kind the client does not offer for that side, a second honor of the same pair
    /// and game.
    /// </summary>
    public void Give(long giverSummonerId, long receiverSummonerId, long gameId, int kind, bool? sameTeam)
    {
        if (receiverSummonerId == giverSummonerId) throw new ArgumentException("A player cannot honor themselves.");
        if (sameTeam is null) throw new ArgumentException("Both players must have played this game.");
        if (kind is < Friendly or > Honorable) throw new ArgumentException("Unknown honor kind.");
        if (sameTeam.Value != (kind != Honorable))
            throw new ArgumentException(kind == Honorable ? "Honorable Opponent is for an opponent." : "This honor is for a teammate.");
        var key = $"{gameId}:{giverSummonerId}:{receiverSummonerId}";
        lock (_gate)
        {
            if (!_state.Given.Add(key)) throw new ArgumentException("This player was already honored for this game.");
            var entry = _state.Summoners.TryGetValue(receiverSummonerId, out var found) ? found : new Entry(new int[5], new int[5]);
            var totals = entry.Totals.ToArray();
            var pending = entry.Pending.ToArray();
            totals[kind]++;
            pending[kind]++;
            _state.Summoners[receiverSummonerId] = new Entry(totals, pending);
            Persist();
        }
    }

    /// <summary>
    /// <c>clientFacadeService.callKudos</c>: one JSON command from the session of <paramref name="account"/>; <paramref name="teams"/> answers,
    /// for a game id, the team of each summoner who played it (null when the account did not play it).
    /// </summary>
    public AsObject Call(PlatformAccount account, string command, Func<long, IReadOnlyDictionary<long, string>?> teams)
    {
        var request = JsonNode.Parse(command) as JsonObject ?? throw new ArgumentException("callKudos takes a JSON object.");
        static long Number(JsonObject request, string name) => request[name] is JsonValue value && value.TryGetValue<double>(out var number)
            && double.IsFinite(number) && Math.Floor(number) == number ? (long)number : throw new ArgumentException($"callKudos: {name} is missing.");
        JsonObject answer;
        switch ((string?)request["commandName"])
        {
            case "GIVE":
                if (Number(request, "giverId") != account.SummonerId) throw new ArgumentException("Honor is given by the session's own summoner.");
                var receiver = Number(request, "receiverId");
                var gameId = Number(request, "gameId");
                var roster = teams(gameId);
                bool? sameTeam = roster is not null && roster.TryGetValue(account.SummonerId, out var mine) && roster.TryGetValue(receiver, out var theirs)
                    ? mine == theirs : null;
                Give(account.SummonerId, receiver, gameId, (int)Number(request, "kudosType"), sameTeam);
                answer = new JsonObject { ["returnCode"] = "SUCCESS" };
                break;
            case "TOTALS":
                answer = new JsonObject { ["totals"] = new JsonArray([.. Totals(Number(request, "summonerId")).Select(n => (JsonNode)n)]) };
                break;
            case "POP_PENDING_KUDOS_COUNTS":
                answer = new JsonObject { ["pendingCounts"] = new JsonArray([.. (PopPending(account.SummonerId) ?? new int[5]).Select(n => (JsonNode)n)]) };
                break;
            default:
                throw new ArgumentException("Unknown callKudos command.");
        }
        return AirWire.Object(AirProtocolNames.LcdsResponseString, ("value", answer.ToJsonString()));
    }

    /// <summary>The login packet's pendingKudosDTO (PendingKudos, pendingCounts), popped; null when nothing is pending.</summary>
    public AsObject? PendingForLogin(long summonerId) => PopPending(summonerId) is { } counts
        ? AirWire.Object(AirProtocolNames.PendingKudosDTO, ("pendingCounts", AirWire.List(counts.Select(n => (object)n).ToArray())))
        : null;

    private void Persist()
    {
        if (_path is null) return;
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(_state, Json));
        File.Move(temporary, _path, overwrite: true);
    }
}
