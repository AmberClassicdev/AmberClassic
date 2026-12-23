using Amberline.Core;

namespace Amberline.Simulation.Combat;

public static partial class CombatRules
{
    /// <summary>
    /// NOT 1.0.0.150, by the project owner's decision of 23 December 2026: the attacks of the monsters below deal 50% more damage to anything
    /// that is not a champion. Patch notes V1.0.0.152: jungle monsters deal 50% bonus damage to non-champions.
    /// </summary>
    public const double MonsterMinionDamageAmp152 = 1.5;

    /// <summary>
    /// The monsters whose character script names the buff MonsterMinionDamageAmp in game release 0.0.0.137 (exe 1.0.0.152). The six Twisted
    /// Treeline camps and Vilemaw have no such script in that release, so they are left as they are.
    /// </summary>
    private static readonly HashSet<string> MonstersWithMinionAmp152 = new(StringComparer.OrdinalIgnoreCase)
    {
        "AncientGolem", "LizardElder", "YoungLizard", "GiantWolf", "wolf", "Wraith", "LesserWraith", "Golem", "SmallGolem", "Dragon", "Worm",
    };

    /// <summary>
    /// What a landed attack of <paramref name="attacker"/> is multiplied by. The buff ships without code; its effect was measured in Riot's
    /// 1.0.0.151 and 1.0.0.152 replays on Shaco's clone, which takes 1.5 times any damage in both:
    /// - the Dragon's attack on the clone against its attack on Shaco (his 2 points of flat reduction added back): 98.19 / 60.38 = 1.63 in
    ///   151, 188.58 / 77.27 = 2.44 in 152, that is 1.5 times more;
    /// - Baron's attack on the clone against Shaco: 497.60 / 217.49 = 2.29 in 152, so his attack, a spell of its own, has it too;
    /// - the Dragon's burn on the clone is 22.50 in both versions: only the attack is raised;
    /// - a hit that lands after its monster died is not raised (Shaco's clone took 20.73 from a young lizard, then
    ///   13.82; Tibbers took 55.97 from the Wraith, then 37.31).
    /// </summary>
    public static double MonsterAttackAmp152(Entity attacker, Entity target) =>
        attacker.Kind == EntityKind.Neutral && attacker.Alive && target.UnitType != UnitType.Hero &&
        MonstersWithMinionAmp152.Contains(attacker.Name)
            ? MonsterMinionDamageAmp152
            : 1.0;
}
