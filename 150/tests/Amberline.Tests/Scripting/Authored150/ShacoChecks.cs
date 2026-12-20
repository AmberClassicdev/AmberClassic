using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>Shaco in a headless 150 match, against what Riot's 151 and 152 replays show of the Deceive hit.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Riot: each Deceive hit from behind is one damage packet and one AbsoluteZero_tar.troy (Backstab's hit hook), and it is the next backstab
    // times the Deceive multiplier (159.0 then 99.7 at rank 2, 189.0 then 104.4 at rank 3). DeceiveCritBonus deals the swing again itself
    // (BBApplyDamage as DAMAGESOURCE_ATTACK): the hit hooks must not run a second time for that hit.
    [Check("authored150.shaco-deceive-hit-from-behind-takes-backstab-once")]
    public static void ShacoDeceiveHitFromBehindTakesBackstabOnce()
    {
        foreach (var behind in new[] { false, true })
        {
            using var match = new Match("Shaco", Team.Order, enemyChampion: "Annie");
            var shaco = match.Hero(0); var annie = match.Hero(1);
            shaco.SkillPoints = 1; match.Runtime.Spells.RankUp(shaco, 0);
            match.Runtime.HeroStats.Refresh(annie);
            match.Runtime.Tick(0.3);
            // Annie looks away from Shaco (behind) or at him.
            annie.Position = new Position2(shaco.Position.X + 300.0, shaco.Position.Z);
            annie.Facing = new Position2(behind ? 1.0 : -1.0, 0.0);
            shaco.Mana = shaco.MaxMana;
            TestAssert.True(Cast150(match, shaco, 0, new Position2(shaco.Position.X + 200.0, shaco.Position.Z)), "Deceive is cast");
            match.Runtime.Tick(0.5);
            match.Runtime.Delivery.Flush(); match.Clear();
            var attackDamage = shaco.AttackDamage; var armor = annie.Armor;
            annie.Facing = new Position2(behind ? 1.0 : -1.0, 0.0);
            Attack150(match, 0, annie);
            var drops = Drops150(match, annie, 1.2);
            TestAssert.True(drops.Count >= 1, "the Deceive attack lands");
            var expected = Mitigated150(attackDamage * 1.4 * (behind ? 1.2 : 1.0), armor);
            TestAssert.Near(expected, drops[0].Damage, 0.6,
                $"Deceive rank 1 deals 140 % of the attack damage{(behind ? ", times Backstab's 1.2 once" : "")}");
            match.Runtime.Delivery.Flush();
            var effects = match.Captures[0].Packets.Count(packet => IsNamedVisual(packet, "AbsoluteZero_tar"));
            TestAssert.Equal(behind ? 1 : 0, effects, "Backstab's effect is created once per hit from behind");
        }
    }
}
