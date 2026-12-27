namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The numbers of the players' own hits. No engine in here.</summary>
public static class HeroBalance
{
    /// <summary>Targets a spell hits at full strength.</summary>
    public const int FullTargets = 4;

    /// <summary>What the nth enemy hit by the same spell takes: all of it for the first four, then 4/5, 4/6, 4/7…</summary>
    public static double AreaShare(int target) => target <= FullTargets ? 1.0 : FullTargets / (double)target;
}
