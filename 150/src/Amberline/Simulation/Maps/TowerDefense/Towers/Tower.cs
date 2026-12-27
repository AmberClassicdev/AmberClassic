using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

public enum TowerAim { First, Last, Strongest, Nearest }

/// <summary>
/// A tower on the map, a small one that a tower built (<see cref="IsPet"/>), or the second half of a fusion (<see cref="IsTwin"/>), which has no
/// unit of its own and strikes from the first half's.
/// </summary>
internal sealed class Tower(TowerDefensePlayer owner, Entity unit, TowerBuild build, Tower? parent = null)
{
    public TowerDefensePlayer Owner { get; } = owner;
    public Entity Unit { get; } = unit;
    public TowerBuild Build { get; } = build;
    public Tower? Parent { get; } = parent;
    public bool IsTwin => Parent is not null && ReferenceEquals(Parent.Unit, Unit);
    public bool IsPet => Parent is not null && !IsTwin;
    /// <summary>The tower the player sees and selects.</summary>
    public Tower Root => Parent?.Root ?? this;
    /// <summary>On a fused tower only, with its <see cref="Twin"/>.</summary>
    public TowerFusion? Fusion { get; init; }
    public Tower? Twin { get; set; }
    public TowerKind Kind => Build.Kind;
    public string Title => Fusion?.Name ?? Kind.Title;
    public double Size => Fusion?.Size ?? Kind.Size;
    public int SellPrice => Fusion is null || Twin is null ? Build.SellPrice(Fired) : TowerBuild.SellPrice(Build.Spent + Twin.Build.Spent + Fusion.Cost, Fired);
    public TowerStats Stats { get; set; } = build.Stats();
    public TowerAim Aim { get; set; }
    public List<Tower> Pets { get; } = [];
    public bool Fired { get; set; }
    public int Kills { get; set; }
    public double Dealt { get; set; }
    /// <summary>The waves that ended with it in the fight, for its rank (<see cref="TowerRanks"/>).</summary>
    public int Waves { get; set; }
    public int Rank => TowerRanks.Of(Root.Waves);
    /// <summary>The marked place it stands on, if any.</summary>
    public PowerSpot? Spot { get; set; }
    /// <summary>The thermal shocks its burn set off.</summary>
    public int Shocks { get; set; }

    /// <summary>Attacks sent whose hit has not come yet.</summary>
    public int Swings { get; set; }
    /// <summary>Hits landed, for the effects that come every n attacks.</summary>
    public int Hits { get; set; }
    public double NextBeat { get; set; }
    public double NextTrap { get; set; }
    public double UltimateReady { get; set; }
    public double HasteUntil { get; set; }
    public double Haste { get; set; }

    /// <summary>From the towers around: the best bonus of each sort counts, they do not add up.</summary>
    public double AuraDamage { get; set; }
    public double AuraSpeed { get; set; }
    public bool AuraDetect { get; set; }
    /// <summary>What the attack speed over the engine's cap (one attack every 0.4 s) becomes: heavier blows.</summary>
    public double Overspeed { get; set; } = 1.0;
    /// <summary>The attacks per second last given to the engine and the client.</summary>
    public double ShownSpeed { get; set; }

    public double Damage => Stats[TowerStat.Damage] * (1.0 + AuraDamage);
    public double Speed(double now) => Stats[TowerStat.Speed] * (1.0 + AuraSpeed + (now < HasteUntil ? Haste : 0.0));
    public bool Detects => Sees || Root.Sees || Root.Twin?.Sees == true;
    private bool Sees => Stats[TowerStat.Detect] > 0 || AuraDetect;
}
