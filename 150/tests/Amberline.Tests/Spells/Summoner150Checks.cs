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

    /// <summary>
    /// Patch notes V1.0.0.144: "Summoner's Insight now correctly works with Promote; it now correctly grants bonus defensive stats." 2012
    /// wiki: "Promote: Increases promoted minion's bonus defensive stats by 15%." The 132 script gives a siege minion 5 x level + 20 armor
    /// and 0.75 x level + 10 magic resist; 150/scripts/Patches/SummonerPromoteSR.lua multiplies them (and the health) by 1.15 with mastery 411.
    /// </summary>
    [Check("spells-summoners-150-promote-with-summoners-insight")]
    public static void PromoteWithSummonersInsight()
    {
        (double Armor, double SpellBlock, double MaxHealth) Promoted(bool insight)
        {
            var runtime = CreateRuntime();
            var hero = Hero(runtime, Team.Order, new Position2(7000.0, 7000.0), ["SummonerPromoteSR", "SummonerFlash"], level: 5);
            if (insight)
                hero.Masteries = MasteryPage.Create(new MasteryCatalog(), new Dictionary<int, int> { [411] = 1 });
            runtime.HeroStats.Refresh(hero);
            var cannon = new Entity(runtime.World.Allocate(UnitType.Minion), EntityKind.Minion, UnitType.Minion, Team.Order,
                new Position2(hero.Position.X + 300.0, hero.Position.Z))
            {
                Name = "Blue_Minion_MechCannon", ChampionName = "Blue_Minion_MechCannon", Health = 700.0, MaxHealth = 700.0,
                Alive = true, Created = true, Visible = true, Radius = 65.0,
            };
            runtime.World.Register(cannon);
            TestAssert.True(runtime.Spells.UnitScripts!.AddShippedBuff(cannon, "PromoteMeBuff", BuffType.Internal, 25000.0) is not null,
                "the siege minion's own PromoteMeBuff");
            Tick(runtime, 0.3);
            var before = (cannon.Armor, cannon.SpellBlock, cannon.MaxHealth);
            TestAssert.True(Cast(runtime, hero, 0, hero.Position), "Promote is cast beside the siege minion");
            Tick(runtime, 0.3);
            TestAssert.True(cannon.Buffs.Any(buff => buff.Name == "SummonerPromoteSR"), "the siege minion is promoted");
            return (cannon.Armor - before.Armor, cannon.SpellBlock - before.SpellBlock, cannon.MaxHealth - before.MaxHealth);
        }

        var plain = Promoted(insight: false);
        var improved = Promoted(insight: true);
        TestAssert.Near(45.0, plain.Armor, 1e-6, "level 5 without the mastery: 45 armor");
        TestAssert.Near(13.75, plain.SpellBlock, 1e-6, "level 5 without the mastery: 13.75 magic resist");
        TestAssert.True(plain.MaxHealth > 0.0, "the promoted minion gains health");
        TestAssert.Near(45.0 * 1.15, improved.Armor, 1e-6, "Summoner's Insight: armor bonus x 1.15");
        TestAssert.Near(13.75 * 1.15, improved.SpellBlock, 1e-6, "Summoner's Insight: magic resist bonus x 1.15");
        TestAssert.Near(plain.MaxHealth * 1.15, improved.MaxHealth, 1e-6, "Summoner's Insight: health bonus x 1.15");
    }

    /// <summary>
    /// Patch notes V1.0.0.134: "Heal and Clarity summoner spells will now restore health/mana to the caster even if they are untargetable when
    /// the summoner spell is cast (Playful, Sanguine Pool, Zhonya's Hourglass)."
    /// </summary>
    [Check("spells-summoners-150-heal-and-clarity-reach-an-untargetable-caster")]
    public static void HealAndClarityReachAnUntargetableCaster()
    {
        var runtime = CreateRuntime();
        var hero = Hero(runtime, Team.Order, SpawnPoint(), ["SummonerHeal", "SummonerMana"], level: 5);
        runtime.HeroStats.Refresh(hero);
        hero.Health = hero.MaxHealth * 0.2;
        hero.Mana = 0.0;
        // What BBSetTargetable(false) leaves on a unit (Sanguine Pool, Playful): nobody may target it.
        hero.NotTargetableToAlly = hero.NotTargetableToEnemy = true;
        Tick(runtime, 0.1);
        var health = hero.Health;
        TestAssert.True(Cast(runtime, hero, 0, hero.Position), "Heal is cast while untargetable");
        Tick(runtime, 0.25);
        // Level 5: 75 + 5 x 25 = 200.
        TestAssert.Near(200.0, hero.Health - health, 1.0, "the untargetable caster is healed");
        TestAssert.True(Cast(runtime, hero, 1, hero.Position), "Clarity is cast while untargetable");
        Tick(runtime, 0.25);
        // Level 5: 160 + 5 x 30 = 310 (the cap is the pool).
        TestAssert.True(hero.Mana >= Math.Min(hero.MaxMana, 310.0) - 5.0, $"the untargetable caster gets its mana back ({hero.Mana} of {hero.MaxMana})");

        // A targetable caster still gets the full amount once, and an ally beside it half of it.
        var caster = Hero(runtime, Team.Order, new Position2(hero.Position.X + 2000.0, hero.Position.Z), ["SummonerMana", "SummonerFlash"], level: 5);
        var ally = Hero(runtime, Team.Order, new Position2(caster.Position.X + 300.0, caster.Position.Z), ["SummonerHeal", "SummonerHaste"], level: 5);
        runtime.HeroStats.Refresh(caster);
        runtime.HeroStats.Refresh(ally);
        caster.MaxMana = ally.MaxMana = 1000.0;
        caster.Mana = ally.Mana = 0.0;
        TestAssert.True(Cast(runtime, caster, 0, caster.Position), "Clarity is cast by a targetable caster");
        Tick(runtime, 0.25);
        TestAssert.True(caster.Mana is >= 310.0 and < 325.0, $"the caster gets 310 once ({caster.Mana})");
        TestAssert.True(ally.Mana is >= 155.0 and < 170.0, $"the ally gets 155 ({ally.Mana})");
    }
}
