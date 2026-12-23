using Amberline.Simulation.Maps.TowerDefense.Rules;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>Which enemies a tower can touch.</summary>
internal static class TowerSight
{
    /// <param name="groundOnly">The tower's blows go under the flying ones.</param>
    /// <param name="detects">The tower sees the cloaked ones.</param>
    public static bool CanStrike(bool groundOnly, bool detects, TowerDefenseEnemy enemy)
    {
        // The demo's enemies are not in the rules' table.
        if (enemy.Spawn.Kind == "demo") return true;
        var traits = TowerDefenseRules.TraitsOf(enemy);
        return !(groundOnly && traits.HasFlag(TdTraits.Flying)) && (detects || !traits.HasFlag(TdTraits.Cloaked));
    }
}
