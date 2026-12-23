using Amberline.Simulation.Maps.TowerDefense.Rules;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>Which enemies a tower can touch.</summary>
internal static class TowerSight
{
    /// <param name="groundOnly">The tower's blows go under the flying ones.</param>
    public static bool Reaches(bool groundOnly, TowerDefenseEnemy enemy) => !(groundOnly && Is(enemy, TdTraits.Flying));

    public static bool Is(TowerDefenseEnemy enemy, TdTraits trait) =>
        // The demo's enemies are not in the rules' table.
        enemy.Spawn.Kind != "demo" && TowerDefenseRules.TraitsOf(enemy).HasFlag(trait);
}
