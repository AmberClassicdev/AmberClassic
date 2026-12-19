using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;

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

    /// <summary>
    /// Barrier, the summoner spell 1.0.0.150 adds (ARAM only; 150/scripts/Spells/SummonerBarrier.lua). The 150 client's texts: "Shields your
    /// champion for 125-550 (depending on champion level) for 4 seconds"; SummonerBarrier.inibin Cooldown 125; Summoner's Resolve (311):
    /// "Barrier: Reduces cooldown by 20 seconds".
    /// </summary>
    [Check("spells-summoners-150-barrier-shields-for-four-seconds")]
    public static void BarrierShields()
    {
        TestAssert.Equal("SummonerBarrier", SummonerLoadout.TryCanonicalFromDisplay("Barrier"), "Barrier is SummonerBarrier");
        var runtime = CreateRuntime();
        var hero = Hero(runtime, Team.Order, SpawnPoint(), ["SummonerBarrier", "SummonerFlash"], level: 5);
        var foe = Hero(runtime, Team.Chaos, new Position2(hero.Position.X + 300.0, hero.Position.Z), ["SummonerHeal", "SummonerHaste"]);
        runtime.HeroStats.Refresh(hero);
        hero.Armor = hero.SpellBlock = 0.0;
        hero.Health = hero.MaxHealth = 1000.0;
        TestAssert.True(Cast(runtime, hero, 0, hero.Position), "Barrier is cast");
        TestAssert.Near(125.0, hero.SummonerCooldowns[0], 1e-9, "Barrier cools for 125");
        Tick(runtime, 0.25);
        TestAssert.True(hero.Buffs.Any(buff => buff.Name == "SummonerBarrier"), "the Barrier buff is on the caster");
        // Level 5: 125 + 4 x 25 = 225.
        TestAssert.True(runtime.Combat.ApplyHit(foe.NetId, hero.NetId, 100.0, DamageType.Physical, DamageSourceKind.Basic), "a first hit resolves");
        TestAssert.Near(1000.0, hero.Health, 1e-6, "the shield takes the first 100");
        TestAssert.True(hero.Buffs.Any(buff => buff.Name == "SummonerBarrier"), "125 of the shield are left");
        TestAssert.True(runtime.Combat.ApplyHit(foe.NetId, hero.NetId, 200.0, DamageType.Magic, DamageSourceKind.Spell), "a second hit resolves");
        TestAssert.Near(925.0, hero.Health, 1e-6, "the shield takes 125 of the next 200");
        TestAssert.False(hero.Buffs.Any(buff => buff.Name == "SummonerBarrier"), "a spent shield ends");

        hero.SummonerCooldowns[0] = 0.0;
        hero.Health = 1000.0;
        TestAssert.True(Cast(runtime, hero, 0, hero.Position), "Barrier is cast again");
        Tick(runtime, 3.5);
        TestAssert.True(hero.Buffs.Any(buff => buff.Name == "SummonerBarrier"), "the shield still holds after 3.5 s");
        Tick(runtime, 0.75);
        TestAssert.False(hero.Buffs.Any(buff => buff.Name == "SummonerBarrier"), "the shield lasts 4 s");
        TestAssert.True(runtime.Combat.ApplyHit(foe.NetId, hero.NetId, 100.0, DamageType.Physical, DamageSourceKind.Basic), "a hit after the shield resolves");
        TestAssert.Near(900.0, hero.Health, 1e-6, "nothing is absorbed after the shield ends");

        var resolved = Hero(runtime, Team.Order, new Position2(hero.Position.X, hero.Position.Z + 300.0), ["SummonerBarrier", "SummonerFlash"], level: 18);
        resolved.Masteries = MasteryPage.Create(new MasteryCatalog(), new Dictionary<int, int> { [311] = 1 });
        runtime.HeroStats.Refresh(resolved);
        resolved.Armor = resolved.SpellBlock = 0.0;
        resolved.Health = resolved.MaxHealth = 2000.0;
        TestAssert.True(Cast(runtime, resolved, 0, resolved.Position), "Barrier is cast with Summoner's Resolve");
        TestAssert.Near(105.0, resolved.SummonerCooldowns[0], 1e-9, "Summoner's Resolve takes 20 s off");
        Tick(runtime, 0.25);
        TestAssert.True(runtime.Combat.ApplyHit(foe.NetId, resolved.NetId, 600.0, DamageType.Physical, DamageSourceKind.Basic), "a hit at level 18 resolves");
        TestAssert.Near(1950.0, resolved.Health, 1e-6, "level 18: the shield takes 550");
    }
}
