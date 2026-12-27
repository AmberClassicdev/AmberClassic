using System.Text.Json;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>What a tower's numbers are called in towers.json. The client's texts are made from the same names (150/tools/towerdefense/pack.py).</summary>
public static class TowerStat
{
    public const string Damage = "damage", Speed = "speed", Range = "range", Splash = "splash", SplashShare = "splashShare", Targets = "targets",
        Slow = "slow", SlowTime = "slowTime", Burn = "burn", BurnTime = "burnTime", Stun = "stun", StunEvery = "stunEvery",
        Push = "push", PushEvery = "pushEvery", Critical = "critical", CriticalDamage = "criticalDamage", Shred = "shred", Weaken = "weaken",
        Percent = "percent", Execute = "execute", AuraDamage = "auraDamage", AuraSpeed = "auraSpeed", AuraRange = "auraRange", AuraDetect = "auraDetect",
        Income = "income", Bounty = "bounty", TrapEvery = "trapEvery", TrapDamage = "trapDamage", TrapSplash = "trapSplash", TrapSlow = "trapSlow",
        TrapStun = "trapStun", Pets = "pets", PetDamage = "petDamage", Detect = "detect",
        WholeMap = "wholeMap", Scorch = "scorch", PetCarry = "petCarry", TrapBounty = "trapBounty", TrapBurn = "trapBurn", KillBlast = "killBlast";

    public static readonly IReadOnlySet<string> All = new HashSet<string>
    {
        Damage, Speed, Range, Splash, SplashShare, Targets, Slow, SlowTime, Burn, BurnTime, Stun, StunEvery, Push, PushEvery, Critical,
        CriticalDamage, Shred, Weaken, Percent, Execute, AuraDamage, AuraSpeed, AuraRange, AuraDetect, Income, Bounty, TrapEvery, TrapDamage,
        TrapSplash, TrapSlow, TrapStun, Pets, PetDamage, Detect, WholeMap, Scorch, PetCarry, TrapBounty, TrapBurn, KillBlast,
    };

    /// <summary>A fusion's bonus multiplies these by one plus its value.</summary>
    public static bool Multiplies(string stat) => stat is Damage or Speed;
    /// <summary>An upgrade gives these a new value: "every n attacks", "every n seconds".</summary>
    public static bool Replaces(string stat) => stat is StunEvery or PushEvery or TrapEvery;
}

public sealed class TowerStats
{
    private readonly Dictionary<string, double> _values;
    private readonly double _baseSpeed;

    public TowerStats(IReadOnlyDictionary<string, double> values)
    {
        _values = new Dictionary<string, double>(values);
        _baseSpeed = this[TowerStat.Speed];
    }

    public double this[string stat] => _values.GetValueOrDefault(stat);
    public double Or(string stat, double absent) => _values.TryGetValue(stat, out var value) ? value : absent;

    /// <summary>
    /// An upgrade adds its values. Attack speed grows by a part of the tower's first speed, so that a cheap upgrade beside a finished branch
    /// adds what it costs and does not multiply everything the branch gave.
    /// </summary>
    public void Apply(IReadOnlyDictionary<string, double> upgrade)
    {
        foreach (var (stat, value) in upgrade)
            _values[stat] = TowerStat.Replaces(stat) ? value : this[stat] + (stat == TowerStat.Speed ? _baseSpeed * value : value);
    }

    /// <summary>A fusion's bonus: a part more of all the damage and attack speed, and it never makes an effect rarer than the branches already made it.</summary>
    public void Strengthen(IReadOnlyDictionary<string, double> bonus)
    {
        foreach (var (stat, value) in bonus)
            _values[stat] = TowerStat.Multiplies(stat) ? this[stat] * (1.0 + value)
                : TowerStat.Replaces(stat) ? this[stat] is > 0 and var already ? Math.Min(already, value) : value
                : this[stat] + value;
    }

    /// <summary>What does not come from the build itself: a rank, a marked place.</summary>
    public void Scale(string stat, double factor)
    {
        if (_values.TryGetValue(stat, out var value)) _values[stat] = value * factor;
    }
}

public sealed record TowerLevel(string Name, int Cost, IReadOnlyDictionary<string, double> Changes);

public sealed record TowerBranch(string Name, string Icon, IReadOnlyList<TowerLevel> Levels);

public enum TowerMode
{
    /// <summary>Basic attacks on one target.</summary>
    Attack,
    /// <summary>Strikes everything in range at each beat.</summary>
    Pulse,
    /// <summary>Strikes everything on the map at each beat.</summary>
    Global,
    /// <summary>Does not strike: everything in range is under its effects all the time.</summary>
    Field,
}

/// <param name="Target">first, strongest (a blow around that enemy), zone (around the tower), all (the map), self, gold.</param>
public sealed record TowerUltimate(string Name, double Cooldown, string Target, string Fx, string Animation, IReadOnlyDictionary<string, double> Values)
{
    public double this[string value] => Values.GetValueOrDefault(value);
}

public sealed record TowerKind(string Id, string Title, string Text, string Skin, int Cost, double Size, bool Magic, bool GroundOnly, TowerMode Mode,
    IReadOnlyDictionary<string, double> Stats, IReadOnlyDictionary<string, string> Fx, TowerUltimate Ultimate, IReadOnlyList<TowerBranch> Branches)
{
    public bool HasTraps => Fx.ContainsKey("trap") || Fx.ContainsKey("trapSkin");
    public bool HasPets => Fx.ContainsKey("pet");
    public bool HasAura => Stats.ContainsKey(TowerStat.AuraRange);
}

/// <summary>
/// Two towers made one, from fusions.json. Both keep what their branches gave them and act together: <paramref name="First"/> gives the body,
/// <paramref name="Second"/> is its twin. The bonus belongs to the pair.
/// </summary>
/// <param name="Aim">What the new tower aims at when it appears.</param>
public sealed record TowerFusion(TowerKind First, TowerKind Second, string Name, IReadOnlyDictionary<string, double> Bonus, TowerAim Aim)
{
    /// <summary>The supplement over the two towers' own prices, in fifties.</summary>
    public const int CostFactor = 3;

    public string Id => First.Id + Second.Id;
    public int Cost => (First.Cost + Second.Cost) * CostFactor / 50 * 50;
    public double Size => Math.Max(First.Size, Second.Size);

    /// <summary>The part of the bonus one half gets: some numbers serve both, traps, small turrets and auras go to the half that has them.</summary>
    public IReadOnlyDictionary<string, double> BonusOf(bool second) => Bonus.Where(change => Takes(change.Key, second)).ToDictionary();

    private bool Takes(string stat, bool second)
    {
        switch (stat)
        {
            case TowerStat.Damage or TowerStat.Speed or TowerStat.Range or TowerStat.Detect or TowerStat.WholeMap or TowerStat.Slow or TowerStat.SlowTime
                or TowerStat.Weaken or TowerStat.Shred or TowerStat.Execute:
                return true;
            case TowerStat.TrapEvery or TowerStat.TrapDamage or TowerStat.TrapSplash or TowerStat.TrapSlow or TowerStat.TrapStun or TowerStat.TrapBurn or TowerStat.TrapBounty:
                return second == !First.HasTraps;
            case TowerStat.Pets or TowerStat.PetDamage:
                return second == !First.HasPets;
            case TowerStat.AuraDamage or TowerStat.AuraSpeed or TowerStat.AuraRange or TowerStat.AuraDetect:
                return second == (!First.HasAura && Second.HasAura);
            default:
                return !second;
        }
    }
}

/// <summary>The towers of towers.json, in the order of the build menu, and the fusions of fusions.json.</summary>
public static class TowerCatalog
{
    public const int Branches = 3, Levels = 4;

    private static readonly Lazy<IReadOnlyList<TowerKind>> Loaded = new(() => Read(Open("towers.json")));
    private static readonly Lazy<IReadOnlyList<TowerFusion>> LoadedFusions = new(() => ReadFusions(Open("fusions.json"), All));

    public static IReadOnlyList<TowerKind> All => Loaded.Value;
    public static IReadOnlyList<TowerFusion> Fusions => LoadedFusions.Value;

    /// <summary>What two towers become together, whichever comes first.</summary>
    public static TowerFusion? Fusion(TowerKind one, TowerKind other) =>
        Fusions.FirstOrDefault(fusion => (fusion.First == one && fusion.Second == other) || (fusion.First == other && fusion.Second == one));

    private static Stream Open(string name) => typeof(TowerCatalog).Assembly.GetManifestResourceStream("TowerDefense." + name)
        ?? throw new InvalidDataException($"{name} is not in the assembly.");

    /// <summary>One line per fusion: first tower, second tower, name, bonus and, if it is not the first enemy, what it aims at.</summary>
    public static IReadOnlyList<TowerFusion> ReadFusions(Stream file, IReadOnlyList<TowerKind> kinds)
    {
        using var json = JsonDocument.Parse(file);
        return json.RootElement.GetProperty("fusions").EnumerateArray().Select(line =>
        {
            var name = line[2].GetString()!;
            return new TowerFusion(kinds.Single(kind => kind.Id == line[0].GetString()), kinds.Single(kind => kind.Id == line[1].GetString()), name,
                Stats(name, line[3]), line.GetArrayLength() > 4 ? Enum.Parse<TowerAim>(line[4].GetString()!) : TowerAim.First);
        }).ToArray();
    }

    public static IReadOnlyList<TowerKind> Read(Stream file)
    {
        using var json = JsonDocument.Parse(file);
        return json.RootElement.GetProperty("towers").EnumerateArray().Select(Kind).ToArray();
    }

    private static TowerKind Kind(JsonElement tower)
    {
        var id = Text(tower, "id");
        var branches = tower.GetProperty("branches").EnumerateArray().Select(branch => new TowerBranch(Text(branch, "name"), Text(branch, "icon"),
            branch.GetProperty("levels").EnumerateArray().Select(level => new TowerLevel(level[0].GetString()!, level[1].GetInt32(), Stats(id, level[2]))).ToArray())).ToArray();
        if (branches.Length != Branches || branches.Any(branch => branch.Levels.Count != Levels))
            throw new InvalidDataException($"{id}: a tower has {Branches} branches of {Levels} levels.");
        var ultimate = tower.GetProperty("ultimate");
        return new TowerKind(id, Text(tower, "title"), Text(tower, "text"), Text(tower, "skin"), tower.GetProperty("cost").GetInt32(), Number(tower, "size", 65),
            Text(tower, "type") == "magic", Number(tower, "ground", 0) != 0, Enum.Parse<TowerMode>(Text(tower, "mode"), ignoreCase: true),
            Stats(id, tower.GetProperty("stats")),
            tower.GetProperty("fx").EnumerateObject().ToDictionary(fx => fx.Name, fx => fx.Value.GetString()!),
            new TowerUltimate(Text(ultimate, "name"), Number(ultimate, "cooldown", 60), Text(ultimate, "target"), Text(ultimate, "fx"),
                ultimate.TryGetProperty("anim", out var animation) ? animation.GetString()! : "",
                ultimate.EnumerateObject().Where(value => value.Value.ValueKind == JsonValueKind.Number).ToDictionary(value => value.Name, value => value.Value.GetDouble())),
            branches);
    }

    private static Dictionary<string, double> Stats(string id, JsonElement stats)
    {
        var values = stats.EnumerateObject().ToDictionary(stat => stat.Name, stat => stat.Value.GetDouble());
        return values.Keys.FirstOrDefault(stat => !TowerStat.All.Contains(stat)) is { } unknown
            ? throw new InvalidDataException($"{id}: no tower has a stat called {unknown}.") : values;
    }

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString()!;
    private static double Number(JsonElement element, string name, double absent) => element.TryGetProperty(name, out var value) ? value.GetDouble() : absent;
}

/// <summary>
/// What a player bought for one tower. One branch may go to the top, a second one half way, and the third then stays closed.
/// </summary>
public sealed class TowerBuild(TowerKind kind)
{
    /// <summary>The level the second branch stops at.</summary>
    public const int SecondBranchTop = 2;
    /// <summary>What a sold tower gives back; everything if it never fired.</summary>
    public const double SellShare = 0.75;

    private readonly int[] _levels = new int[TowerCatalog.Branches];

    public TowerKind Kind { get; } = kind;
    public IReadOnlyList<int> Levels => _levels;
    public int Spent { get; private set; } = kind.Cost;
    /// <summary>The ultimate comes with the last level of a branch.</summary>
    public bool AtTop => _levels.Contains(TowerCatalog.Levels);

    public TowerLevel? Next(int branch) => _levels[branch] < TowerCatalog.Levels ? Kind.Branches[branch].Levels[_levels[branch]] : null;

    public bool IsOpen(int branch)
    {
        var next = _levels[branch] + 1;
        if (next > TowerCatalog.Levels) return false;
        var others = _levels.Where((_, other) => other != branch).ToArray();
        if (_levels[branch] == 0 && others.All(level => level > 0)) return false;
        return next <= SecondBranchTop || others.All(level => level <= SecondBranchTop);
    }

    public void Upgrade(int branch)
    {
        if (!IsOpen(branch)) throw new InvalidOperationException($"{Kind.Id}: branch {branch} is closed at level {_levels[branch]}.");
        Spent += Next(branch)!.Cost;
        _levels[branch]++;
    }

    public int SellPrice(bool fired) => SellPrice(Spent, fired);
    public static int SellPrice(int spent, bool fired) => fired ? (int)Math.Floor(spent * SellShare) : spent;

    public TowerStats Stats()
    {
        var stats = new TowerStats(Kind.Stats);
        for (var branch = 0; branch < _levels.Length; branch++)
            for (var level = 0; level < _levels[branch]; level++) stats.Apply(Kind.Branches[branch].Levels[level].Changes);
        return stats;
    }
}
