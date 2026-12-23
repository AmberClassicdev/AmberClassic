namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>What an enemy is, for the towers that can or cannot deal with it.</summary>
[Flags]
public enum TdTraits
{
    None = 0,
    /// <summary>Only a tower or a champion that reveals can target it.</summary>
    Cloaked = 1,
    /// <summary>Attacks that strike the ground pass under it.</summary>
    Flying = 2,
    /// <summary>Heals the enemies around it (<see cref="TdEnemyKind.HealPerSecond"/>, <see cref="TdEnemyKind.HealRadius"/>).</summary>
    Healer = 4,
    /// <summary>Releases its <see cref="TdEnemyKind.Cargo"/> where it dies.</summary>
    Carrier = 8,
    Boss = 16,
}

/// <summary>What a boss does when its health falls to <paramref name="AtHealth"/> of its maximum.</summary>
/// <param name="AtHealth">Fraction of the maximum health, in ]0, 1[.</param>
/// <param name="Summon">The kind that appears around the boss, if any.</param>
/// <param name="SummonCount">How many of them.</param>
/// <param name="SpeedFactor">The boss's speed from then on, relative to its own base speed.</param>
/// <param name="AddsTraits">Traits the boss has from then on.</param>
public sealed record TdBossPhase(double AtHealth, string? Summon = null, int SummonCount = 0, double SpeedFactor = 1.0,
    TdTraits AddsTraits = TdTraits.None);

/// <summary>
/// One type of enemy. Its health and gold are not here: a wave has a health budget and a purse (<see cref="TdBalance"/>), and
/// <see cref="Weight"/> is the enemy's part of both. Armor and magic resistance are LoL's (damage x 100 / (100 + value)).
/// </summary>
public sealed record TdEnemyKind(string Id, double Weight, double Speed, int Lives, double Armor = 0, double MagicResist = 0,
    TdTraits Traits = TdTraits.None)
{
    /// <summary>
    /// On its part of a wave's health: what the same towers stop of this kind, against ordinary enemies. Below 1 for those that few towers see
    /// or that walk alone in front of blasts made for a crowd.
    /// </summary>
    public double HealthFactor { get; init; } = 1.0;

    /// <summary>The kind and number a <see cref="TdTraits.Carrier"/> releases.</summary>
    public string? Cargo { get; init; }

    public int CargoCount { get; init; }

    /// <summary>Fraction of the healed enemy's maximum health, per second.</summary>
    public double HealPerSecond { get; init; }

    public double HealRadius { get; init; }

    public IReadOnlyList<TdBossPhase> Phases { get; init; } = [];

    public bool Is(TdTraits trait) => (Traits & trait) != 0;
}

/// <summary>Every enemy type. Speeds are game units per second.</summary>
public static class TdEnemyKinds
{
    public const string Grunt = "grunt";
    public const string Runner = "runner";
    public const string Swarmling = "swarmling";
    public const string Armored = "armored";
    public const string Warded = "warded";
    public const string Phantom = "phantom";
    public const string Flyer = "flyer";
    public const string Mender = "mender";
    public const string Carrier = "carrier";
    public const string BossJuggernaut = "boss_juggernaut";
    public const string BossBroodmother = "boss_broodmother";
    public const string BossShade = "boss_shade";
    public const string BossTitan = "boss_titan";

    /// <summary>The part of a carrier's health and gold that is the carrier's own; its cargo shares the rest.</summary>
    public const double CarrierOwnShare = 0.4;

    /// <summary>The bosses' <see cref="TdEnemyKind.HealthFactor"/>.</summary>
    private const double BossHealthFactor = 0.5;

    private static readonly Dictionary<string, TdEnemyKind> Kinds = new TdEnemyKind[]
    {
        new(Grunt, 1.0, 300, 1),
        new(Runner, 0.6, 480, 1),
        new(Swarmling, 0.35, 340, 1) { HealthFactor = 1.3 },
        new(Armored, 1.8, 240, 2, Armor: 120),
        new(Warded, 1.6, 270, 2, MagicResist: 120) { HealthFactor = 0.7 },
        new(Phantom, 1.0, 320, 1, Traits: TdTraits.Cloaked) { HealthFactor = 0.5 },
        new(Flyer, 1.1, 340, 1, Traits: TdTraits.Flying),
        new(Mender, 1.4, 270, 2, MagicResist: 30, Traits: TdTraits.Healer) { HealPerSecond = 0.02, HealRadius = 450 },
        new(Carrier, 3.0, 240, 2, Armor: 30, Traits: TdTraits.Carrier) { Cargo = Swarmling, CargoCount = 5 },
        new(BossJuggernaut, 10, 190, 20, Armor: 80, MagicResist: 20, Traits: TdTraits.Boss)
        {
            HealthFactor = BossHealthFactor,
            Phases = [new(0.4, SpeedFactor: 1.5)],
        },
        new(BossBroodmother, 10, 200, 20, Armor: 30, MagicResist: 50, Traits: TdTraits.Boss)
        {
            HealthFactor = BossHealthFactor,
            Phases = [new(0.75, Swarmling, 6), new(0.5, Swarmling, 8), new(0.25, Runner, 6)],
        },
        new(BossShade, 10, 230, 20, Armor: 30, MagicResist: 60, Traits: TdTraits.Boss)
        {
            HealthFactor = 0.4,
            Phases = [new(0.6, AddsTraits: TdTraits.Cloaked), new(0.3, Phantom, 4, SpeedFactor: 1.25, AddsTraits: TdTraits.Cloaked)],
        },
        new(BossTitan, 10, 180, 40, Armor: 50, MagicResist: 50, Traits: TdTraits.Boss)
        {
            HealthFactor = BossHealthFactor,
            Phases = [new(0.75, Armored, 4), new(0.5, Mender, 3, SpeedFactor: 1.2), new(0.25, Carrier, 2, SpeedFactor: 1.4)],
        },
    }.ToDictionary(kind => kind.Id, StringComparer.Ordinal);

    public static IReadOnlyCollection<TdEnemyKind> All => Kinds.Values;

    public static TdEnemyKind Get(string id) =>
        Kinds.TryGetValue(id, out var kind) ? kind : throw new ArgumentException($"Unknown Tower Defense enemy '{id}'.", nameof(id));
}
