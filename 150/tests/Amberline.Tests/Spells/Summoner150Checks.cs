using Amberline.Core;
using Amberline.Core.Buffs;

namespace Amberline.Tests;

/// <summary>Summoner spell rules that changed between 1.0.0.132 and 1.0.0.150 and that the request gates carry (not a script).</summary>
public static partial class SummonerAdvancedChecks
{
    /// <summary>
    /// Patch notes V1.0.0.142: "Ignite: no longer usable on minions. Still usable on jungle monsters." The 1.0.0.150 SummonerDot.inibin
    /// carries the flag (text "| IgnoreLaneMinion", bit 0x40000000).
    /// </summary>
    [Check("spells-summoners-150-ignite-refuses-lane-minions")]
    public static void IgniteRefusesLaneMinions()
    {
        var runtime = CreateRuntime();
        var caster = Hero(runtime, Team.Order, new Position2(7000.0, 7000.0), ["SummonerDot", "SummonerFlash"], level: 5);
        Entity Unit(EntityKind kind, UnitType type, Team team, double dx, MinionType? lane)
        {
            var unit = new Entity(runtime.World.Allocate(type), kind, type, team, new Position2(caster.Position.X + dx, caster.Position.Z))
            {
                Name = "Fixture", ChampionName = "Annie", Health = 1000.0, MaxHealth = 1000.0, Alive = true, Created = true, Visible = true,
                Radius = 35.0, MinionType = lane,
            };
            runtime.World.Register(unit);
            return unit;
        }

        var minion = Unit(EntityKind.Minion, UnitType.Minion, Team.Chaos, 300.0, MinionType.Melee);
        TestAssert.True(runtime.Spells.CanSeeTarget(caster, minion), "the lane minion is in sight");
        TestAssert.False(Cast(runtime, caster, 0, minion.Position, minion.NetId), "Ignite is refused on an enemy lane minion");
        TestAssert.Equal(0.0, caster.SummonerCooldowns[0], "a refused Ignite spends no cooldown");
        TestAssert.False(minion.Buffs.Any(buff => buff.Name == "SummonerDot"), "the lane minion is not ignited");

        var monster = Unit(EntityKind.Neutral, UnitType.Monster, Team.Neutral, 350.0, null);
        TestAssert.True(Cast(runtime, caster, 0, monster.Position, monster.NetId), "Ignite is still usable on a jungle monster");
        TestAssert.True(monster.Buffs.Any(buff => buff.Name == "SummonerDot"), "the monster burns");

        caster.SummonerCooldowns[0] = 0.0;
        var foe = Hero(runtime, Team.Chaos, new Position2(caster.Position.X + 400.0, caster.Position.Z), ["SummonerHeal", "SummonerHaste"]);
        TestAssert.True(Cast(runtime, caster, 0, foe.Position, foe.NetId), "Ignite is usable on an enemy champion");
    }

    /// <summary>
    /// Patch notes V1.0.0.139: "Fixed a bug where Teleport could be used after being affected by crowd control effects." The
    /// 1.0.0.150 SummonerTeleport.inibin has CanCastWhileDisabled 0 (1.0.0.132: 1).
    /// </summary>
    [Check("spells-summoners-150-teleport-refused-under-control")]
    public static void TeleportRefusedUnderControl()
    {
        var runtime = CreateRuntime();
        var hero = Hero(runtime, Team.Order, SpawnPoint(), ["SummonerTeleport", "SummonerDot"]);
        var foe = Hero(runtime, Team.Chaos, new Position2(hero.Position.X + 900.0, hero.Position.Z), ["SummonerHeal", "SummonerHaste"]);
        var target = new Entity(runtime.World.Allocate(UnitType.Minion), EntityKind.Minion, UnitType.Minion, Team.Order,
            new Position2(hero.Position.X + 300.0, hero.Position.Z))
        {
            Name = "Minion_Basic", ChampionName = "Annie", Health = 1000.0, MaxHealth = 1000.0, Alive = true, Created = true, Radius = 35.0,
        };
        runtime.World.Register(target);

        TestAssert.True(runtime.Buffs.AddBuff(hero, "Stun", BuffType.Stun, 1.0, foe.NetId, canMitigateDuration: false) is not null,
            "the stun lands");
        TestAssert.False(Cast(runtime, hero, 0, target.Position, target.NetId), "a stunned caster cannot start Teleport");
        TestAssert.Equal("SummonerTeleport", hero.SummonerSpells[0], "the slot is unchanged");
        TestAssert.Equal(0.0, hero.SummonerCooldowns[0], "no cooldown is spent");

        runtime.Buffs.TickBuffs(hero, 1.1);
        TestAssert.False(hero.Buffs.Any(buff => buff.Type == BuffType.Stun), "the stun ended");
        TestAssert.True(Cast(runtime, hero, 0, target.Position, target.NetId), "Teleport casts once the control is over");
    }
}
