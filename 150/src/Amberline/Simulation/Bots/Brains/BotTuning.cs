using System.Text.Json;
using System.Text.Json.Nodes;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT SUNDIAL (Amber Classic): the utility brain's fight policy as numbers a server operator can change without a new build. Three
/// profiles are built in (easy: Sundial's own values and a slower reaction; normal: this port's aggressive tuning of 17 December 2026;
/// hard: a bolder one). <c>bots-tuning.json</c>, found in the match's folder or one of its parents (the platform's data folder), or at
/// <c>AMBERLINE_BOT_TUNING</c>, overrides any value of any profile and may add profiles:
/// <code>{ "profiles": { "hard": { "FightOdds": 1.4 }, "test": { "base": "normal", "TradePause": 0.5 } } }</code>
/// </summary>
public sealed record BotTuning
{
    public string Name { get; init; } = "normal";

    /// <summary>Health fraction below which a big threat sends it home.</summary>
    public double ThreatHealth { get; init; } = 0.45;
    /// <summary>
    /// Health fraction below which it does not go all in for a kill. Amber Classic (owner, 18 December 2026: "a bit more all-in, it's
    /// dull"): normal 0.3 -> 0.25, burst share 0.8 -> 0.75, fight odds 1.1 -> 1.2; hard 0.25 -> 0.2, 0.7 -> 0.65, 1.25 -> 1.35.
    /// Unmeasured; bots-tuning.json puts the old values back.
    /// </summary>
    public double AllinHealthFloor { get; init; } = 0.25;
    /// <summary>Share of a hero's health its ready burst must reach for an all-in kill.</summary>
    public double BurstShare { get; init; } = 0.75;
    /// <summary>Team fight: health fraction it needs, reach beyond its attack, and the enemy power it accepts against its side's (0: none).</summary>
    public double FightHealth { get; init; } = 0.4;
    public double FightReach { get; init; } = 700.0;
    public double FightOdds { get; init; } = 1.2;
    /// <summary>A trade's length and the pause after it (seconds: base and random spread).</summary>
    public double TradeBurst { get; init; } = 3.0;
    public double TradeBurstSpread { get; init; } = 3.0;
    public double TradePause { get; init; } = 1.5;
    public double TradePauseSpread { get; init; } = 4.0;
    /// <summary>Share of its health the enemy wave may cost it before a trade is held back.</summary>
    public double TradeWaveCost { get; init; } = 0.4;
    /// <summary>Mana fraction kept for an all-in; the target's health below which the ultimate goes out of an all-in.</summary>
    public double ManaReserve { get; init; } = 0.1;
    public double UltBelow { get; init; } = 0.6;
    /// <summary>Health below which an enemy close sends it back; health below which being outnumbered does; health it needs to poke from afar.</summary>
    public double RetreatLow { get; init; } = 0.25;
    public double OutnumberedHealth { get; init; } = 0.6;
    public double PokeHealth { get; init; } = 0.35;
    /// <summary>Its decisions come this many times the base period apart (slower reactions above 1).</summary>
    public double ThinkEvery { get; init; } = 1.0;
    /// <summary>
    /// Amber Classic (owner, 17 December 2026: side-step skillshots, fallibly by profile): the chance it tries to dodge a line missile
    /// coming at it, and the time it takes to see it (seconds).
    /// </summary>
    public double DodgeChance { get; init; } = 0.7;
    public double DodgeReaction { get; init; } = 0.25;
    /// <summary>
    /// The jungler's first camp: "strong" (a buff for the champions of <see cref="StrongJunglers"/>, a small camp for the others), "all"
    /// (a buff for every jungler) or "none" (a small camp, as before 17 December 2026). Blue for a mana user, red otherwise.
    /// </summary>
    public string BuffFirst { get; init; } = "strong";
    /// <summary>
    /// Amber Classic (owner, 18 December 2026): on Summoner's Rift every jungler opens at its blue and clears its side in order (blue,
    /// wolves, wraiths, red, golems) before choosing its own way. Overrides <see cref="BuffFirst"/> there.
    /// </summary>
    public bool FullClear { get; init; } = true;
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: Sundial's human brain ported): the brain's decisions go through a person's limits (reaction
    /// time to enemy heroes, click intervals and lengths, commitment before turning back, a gap between two keys). False: acts go out at once.
    /// </summary>
    public bool Human { get; init; } = true;
    /// <summary>NOT RETAIL (Amber Classic): the bots' team chat calls, "en" (default, owner 17 December 2026), "fr" or "off".</summary>
    public string Chat { get; init; } = "en";
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "each difficulty brings its mistakes: moving, calculating, judging", and teamwork):
    /// the chance it plays a team rule (chains, follow-ups, peel, leash, gank help, trap setups); its own damage misread by up to this
    /// share either way (8 s at a time); the chance it misjudges danger for 8 s (too bold or too careful); a skillshot's point off by up
    /// to this; its walking goal off by up to this; the share of last hits it gets wrong. The mistakes apply with <see cref="Human"/> on.
    /// </summary>
    public double Teamwork { get; init; } = 0.75;
    public double CalcError { get; init; } = 0.15;
    public double Misjudge { get; init; } = 0.06;
    public double AimError { get; init; } = 40.0;
    public double MoveSlop { get; init; } = 40.0;
    public double LastHitSlip { get; init; } = 0.3;
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "the bots are rather passive, even in hard"): a person's combo counted this many times a bot's
    /// in the danger it reads (1.4 since 17 December, unmeasured), and the kill margin it wants on a person (1.25). Hard 1.15 / 1.1, easy
    /// 1.5 / 1.35. The learned threat (BotMemory) corrects it further once it has 20 fights.
    /// </summary>
    public double PersonThreat { get; init; } = 1.4;
    public double PersonBurst { get; init; } = 1.25;
    /// <summary>
    /// 1.0.0.150 (owner, 22 December 2026: the bots' overhaul): it plays with its team's mind (<see cref="Brains.TeamMind"/>), and how far off,
    /// in heroes' worth either way, it reads the team's estimate of a fight.
    /// </summary>
    public bool TeamMind { get; init; } = true;
    public double FightRead { get; init; } = 0.4;
    /// <summary>
    /// ARAM's stance (<c>TeamMind.Abyss.cs</c>), in heroes' worth the fight is expected to win: the team goes in at Engage, stays in down to Keep
    /// and falls back to its turret at Leave. Spend: the gold with which a bot nearly dead goes down fighting (0: never).
    /// </summary>
    public double AbyssEngage { get; init; } = 0.2;
    public double AbyssKeep { get; init; } = -0.5;
    public double AbyssLeave { get; init; } = -1.2;
    public double AbyssSpend { get; init; } = 900.0;
    public string[] StrongJunglers { get; init; } = ["Warwick", "Udyr", "Nunu", "LeeSin", "Shyvana", "Jax", "XinZhao", "Trundle"];

    /// <summary>The jungler of <paramref name="champion"/> opens at a buff.</summary>
    public bool OpensAtBuff(string champion) => BuffFirst.Trim().ToLowerInvariant() switch
    {
        "all" => true,
        "none" => false,
        _ => StrongJunglers.Any(name => name.Equals(champion, StringComparison.OrdinalIgnoreCase)),
    };

    public static BotTuning Easy { get; } = new()
    {
        Name = "easy", ThreatHealth = 0.6, AllinHealthFloor = 0.35, BurstShare = 1.0, FightOdds = 0.0, TradeBurst = 1.5, TradeBurstSpread = 2.5,
        TradePause = 5.0, TradePauseSpread = 15.0, TradeWaveCost = 0.2, ManaReserve = 0.2, UltBelow = 0.4, RetreatLow = 0.35,
        OutnumberedHealth = 0.75, PokeHealth = 0.45, ThinkEvery = 2.5, DodgeChance = 0.3, DodgeReaction = 0.4,
        Teamwork = 0.3, CalcError = 0.35, Misjudge = 0.25, AimError = 140.0, MoveSlop = 160.0, LastHitSlip = 0.6,
        PersonThreat = 1.5, PersonBurst = 1.35, FightRead = 0.9,
    };

    public static BotTuning Normal { get; } = new();

    public static BotTuning Hard { get; } = new()
    {
        Name = "hard", ThreatHealth = 0.4, AllinHealthFloor = 0.2, BurstShare = 0.65, FightHealth = 0.35, FightReach = 800.0, FightOdds = 1.35,
        TradeBurst = 3.5, TradeBurstSpread = 3.0, TradePause = 1.0, TradePauseSpread = 3.0, TradeWaveCost = 0.5, ManaReserve = 0.05,
        UltBelow = 0.7, RetreatLow = 0.2, OutnumberedHealth = 0.5, PokeHealth = 0.3, DodgeChance = 0.9, DodgeReaction = 0.15,
        Teamwork = 1.0, CalcError = 0.05, Misjudge = 0.03, AimError = 20.0, MoveSlop = 25.0, LastHitSlip = 0.04,
        PersonThreat = 1.15, PersonBurst = 1.1, FightRead = 0.08,
    };

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The profiles: the built-in ones with the file's changes, and the file's own.</summary>
    public sealed class Set
    {
        private readonly Dictionary<string, BotTuning> _profiles;
        public string Source { get; }
        public string? Error { get; }

        internal Set(Dictionary<string, BotTuning> profiles, string source, string? error)
        {
            _profiles = profiles;
            Source = source;
            Error = error;
        }

        public IReadOnlyCollection<string> Names => _profiles.Keys;

        /// <summary>The named profile; an unknown or empty name: normal.</summary>
        public BotTuning this[string? name] =>
            name is { Length: > 0 } && _profiles.TryGetValue(name.Trim(), out var tuning) ? tuning : _profiles["normal"];
    }

    public static Set BuiltIn() => new(new(StringComparer.OrdinalIgnoreCase) { ["easy"] = Easy, ["normal"] = Normal, ["hard"] = Hard }, "built-in", null);

    /// <summary>The profiles of the file at <paramref name="path"/> (none or unreadable: the built-in ones, with the reason).</summary>
    public static Set Load(string? path)
    {
        var set = BuiltIn();
        if (path is null || !File.Exists(path)) return set;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("not a JSON object");
            var profiles = new Dictionary<string, BotTuning>(StringComparer.OrdinalIgnoreCase) { ["easy"] = Easy, ["normal"] = Normal, ["hard"] = Hard };
            if (root["profiles"] is JsonObject listed)
                foreach (var (name, node) in listed)
                {
                    if (node is not JsonObject changes) continue;
                    var basis = profiles.TryGetValue(name, out var own) ? own
                        : changes["base"]?.GetValue<string>() is { } b && profiles.TryGetValue(b, out var named) ? named : Normal;
                    var merged = JsonSerializer.SerializeToNode(basis, Json)!.AsObject();
                    foreach (var (key, value) in changes)
                    {
                        if (key.Equals("base", StringComparison.OrdinalIgnoreCase)) continue;
                        var known = merged.Select(p => p.Key).FirstOrDefault(k => k.Equals(key, StringComparison.OrdinalIgnoreCase))
                            ?? throw new JsonException($"profile '{name}': unknown setting '{key}'");
                        merged[known] = value?.DeepClone();
                    }
                    merged["Name"] = name;
                    profiles[name] = merged.Deserialize<BotTuning>(Json)!;
                }
            return new Set(profiles, path, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            return new Set(set.Names.ToDictionary(n => n, n => set[n], StringComparer.OrdinalIgnoreCase), "built-in", $"{path}: {exception.Message}");
        }
    }

    /// <summary>The tuning file for a match: <c>AMBERLINE_BOT_TUNING</c>, else <c>bots-tuning.json</c> in the folder or up to five parents.</summary>
    public static string? Find(string? folder)
    {
        if (Environment.GetEnvironmentVariable("AMBERLINE_BOT_TUNING") is { Length: > 0 } explicitPath) return explicitPath;
        var directory = folder is null ? null : new DirectoryInfo(folder);
        for (var level = 0; directory is not null && level <= 5; level++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "bots-tuning.json");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
