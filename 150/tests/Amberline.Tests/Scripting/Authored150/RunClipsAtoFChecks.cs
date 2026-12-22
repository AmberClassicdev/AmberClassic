using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL: the clips Riot's servers put in place of a champion's own (packet 0x68) in the 1.0.0.150 to 152 replays, champions A to F.
/// The sources are in the scripts' own comments (150/scripts). Rengar's are in RengarChecks.cs.
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private static string? Clip150(Entity hero, string name) => hero.ScriptAnimationOverrides.GetValueOrDefault(name);

    private static void SpeedTo150(Match match, Entity hero, double speed)
    {
        if (hero.Buffs.FirstOrDefault(b => b.Name == "ProbeHaste") is { } old) match.Runtime.Buffs.RemoveBuff(hero, old.Slot);
        match.Runtime.Tick(0.1);
        if (speed > hero.Speed)
            match.Runtime.Buffs.AddBuff(hero, "ProbeHaste", BuffType.Haste, 60.0, hero.NetId, new BuffPayload { MoveSpeedPercent = speed / hero.Speed - 1.0 });
        match.Runtime.Tick(0.6);
        if (speed > 0.0) TestAssert.Near(speed, hero.Speed, 0.05, "the speed asked for");
    }

    private static void DieAndReturn150(Match match, Entity hero)
    {
        hero.Alive = false;
        hero.Health = 0.0;
        match.Runtime.Combat.ScheduleRespawn(hero);
        for (var t = 0; t < 900 && !hero.Alive; t++) match.Runtime.Tick(0.1);
        TestAssert.True(hero.Alive, $"{hero.ChampionName} is back alive");
    }

    private static int ClipPackets150(Match match, double seconds)
    {
        match.Clear();
        return string.Join("\n", Steps150(match, seconds)).Split("SetAnimStates").Length - 1;
    }

    [Check("scripting.authored150-ashe-runs-faster-from-355-and-405")]
    public static void AsheRun()
    {
        for (var skin = 0; skin <= 5; skin++)
        {
            var (match, ashe, _) = Setup150("Ashe", 3000.0);
            using var __ = match;
            ashe.SkinId = skin;
            match.Runtime.Tick(0.6);
            TestAssert.Equal(null, Clip150(ashe, "run"), $"skin {skin}: the plain run at {ashe.Speed}");
            foreach (var (speed, clip) in new (double, string?)[] { (354.6, null), (355.1, "Run2"), (404.2, "Run2"), (405.1, "Run3"), (380.0, "Run2"), (0.0, null) })
            {
                SpeedTo150(match, ashe, speed);
                TestAssert.Equal(clip, Clip150(ashe, "run"), $"skin {skin}: the run at {ashe.Speed}");
                TestAssert.Equal(0, ClipPackets150(match, 1.0), $"skin {skin}: sent once, not on every pass");
            }
            DieAndReturn150(match, ashe);
            SpeedTo150(match, ashe, 410.0);
            TestAssert.Equal("Run3", Clip150(ashe, "run"), $"skin {skin}: still followed after a death");
        }
    }

    [Check("scripting.authored150-zombie-brand-runs-chases-and-rises")]
    public static void BrandRun()
    {
        foreach (var skin in new[] { 0, 4 })
        {
            var zombie = skin == 4;
            var (match, brand, annie) = Setup150("Brand", 3000.0);
            using var __ = match;
            brand.SkinId = skin;
            brand.Facing = new Position2(1.0, 0.0);
            SpeedTo150(match, brand, 366.8);
            TestAssert.Equal(null, Clip150(brand, "run"), $"skin {skin}: the plain run at 366.8");
            SpeedTo150(match, brand, 387.0);
            TestAssert.Equal(zombie ? "Run_fast" : null, Clip150(brand, "run"), $"skin {skin}: the fast run, nobody near");
            foreach (var (gap, clip) in new[] { (1300.0, "Run_Chase"), (-1300.0, "Run_fast"), (1500.0, "Run_fast"), (600.0, "Run_Chase") })
            {
                annie.Position = new Position2(brand.Position.X + gap, brand.Position.Z);
                match.Runtime.Tick(0.6);
                var seen = match.Runtime.Spells.CanSeeTarget(brand, annie);
                TestAssert.Equal(!zombie ? null : seen ? clip : "Run_fast", Clip150(brand, "run"), $"skin {skin}: Annie at {gap}, seen {seen}");
                if (gap == 600.0) TestAssert.True(seen, "Annie at 600 is seen");
                TestAssert.Equal(0, ClipPackets150(match, 1.0), $"skin {skin}: sent once, not on every pass");
            }
            SpeedTo150(match, brand, 0.0);
            TestAssert.Equal(null, Clip150(brand, "run"), $"skin {skin}: the plain run again");
            DieAndReturn150(match, brand);
            TestAssert.Equal(zombie ? "Respawn" : null, Clip150(brand, "idle1"), $"skin {skin}: rising from the grave");
            match.Runtime.Tick(3.0);
            TestAssert.Equal(zombie ? "Respawn" : null, Clip150(brand, "idle1"), $"skin {skin}: for as long as he stands");
            match.Runtime.Movement.SetMoveOrder(brand.NetId, new Position2(brand.Position.X + 600.0, brand.Position.Z + 600.0));
            match.Runtime.Tick(0.6);
            TestAssert.Equal(null, Clip150(brand, "idle1"), $"skin {skin}: until he walks off");
            TestAssert.False(HasBuff150(brand, "BrandZombieResurrection"), "and the buff is gone");
        }
    }

    [Check("scripting.authored150-diana-runs-by-speed-and-slow")]
    public static void DianaRun()
    {
        foreach (var skin in new[] { 0, 1 })
        {
            var (match, diana, annie) = Setup150("Diana", 3000.0);
            using var __ = match;
            diana.SkinId = skin;
            diana.Facing = new Position2(1.0, 0.0);
            SpeedTo150(match, diana, 384.8);
            TestAssert.Equal(null, Clip150(diana, "run"), $"skin {skin}: the plain run at 384.8");
            SpeedTo150(match, diana, 390.1);
            TestAssert.Equal("Run_fast", Clip150(diana, "run"), $"skin {skin}: the fast run at 390.1");
            TestAssert.Equal(0, ClipPackets150(match, 1.0), $"skin {skin}: sent once, not on every pass");
            foreach (var (gap, clip) in new[] { (3000.0, "Run_slow"), (600.0, "Run_slow"), (-600.0, "Run_slow_back"), (-3000.0, "Run_slow") })
            {
                annie.Position = new Position2(diana.Position.X + gap, diana.Position.Z);
                match.Runtime.Buffs.AddBuff(diana, "ProbeSlow", BuffType.Slow, 1.0, annie.NetId, new BuffPayload { MoveSpeedPercent = -0.1 });
                match.Runtime.Tick(0.6);
                TestAssert.Equal(clip, Clip150(diana, "run"), $"skin {skin}: slowed, Annie at {gap}");
                match.Runtime.Tick(1.0);
                TestAssert.Equal("Run_fast", Clip150(diana, "run"), $"skin {skin}: the slow is over ({diana.Speed})");
            }
            DieAndReturn150(match, diana);
            SpeedTo150(match, diana, 400.0);
            TestAssert.Equal("Run_fast", Clip150(diana, "run"), $"skin {skin}: still followed after a death");
            SpeedTo150(match, diana, 0.0);
            TestAssert.Equal(null, Clip150(diana, "run"), $"skin {skin}: the plain run again");
        }
    }

    [Check("scripting.authored150-evelynn-sneaks-with-her-second-run")]
    public static void EvelynnRun()
    {
        var (match, evelynn, annie) = Setup150("Evelynn", 3000.0);
        using var _ = match;
        TestAssert.Equal(null, Clip150(evelynn, "run"), "the plain run while revealed");
        match.Runtime.Tick(7.0);
        TestAssert.True(HasBuff150(evelynn, "EvelynnStealthMarker"), "stealthed");
        TestAssert.Equal("Run2", Clip150(evelynn, "run"), "the stealthed run");
        annie.Position = new Position2(evelynn.Position.X + 100.0, evelynn.Position.Z);
        TestAssert.True(Cast150(match, evelynn, 2, annie.Position, annie), "Ravage is cast");
        match.Runtime.Tick(0.5);
        TestAssert.False(HasBuff150(evelynn, "EvelynnStealthMarker"), "revealed");
        TestAssert.Equal(null, Clip150(evelynn, "run"), "the plain run again");
    }

    [Check("scripting.authored150-spider-elise-clips-of-w-and-e")]
    public static void EliseClips()
    {
        var (match, elise, _) = Setup150("Elise", 3000.0);
        using var __ = match;
        TestAssert.True(Cast150(match, elise, 3, elise.Position), "Spider Form");
        match.Runtime.Tick(1.0);
        TestAssert.True(Cast150(match, elise, 1, elise.Position), "Skittering Frenzy");
        match.Runtime.Tick(0.3);
        TestAssert.Equal("Spell2", Clip150(elise, "run"), "the frenzied run");
        match.Runtime.Tick(3.0);
        TestAssert.False(HasBuff150(elise, "EliseSpiderW"), "the frenzy is over");
        TestAssert.Equal(null, Clip150(elise, "run"), "the spider's run again");
        TestAssert.True(Cast150(match, elise, 2, elise.Position), "Rappel");
        match.Runtime.Tick(0.6);
        TestAssert.True(HasBuff150(elise, "EliseSpiderE"), "in the air");
        TestAssert.Equal("Ult_D", Clip150(elise, "idle1"), "hanging");
        for (var t = 0; t < 60 && HasBuff150(elise, "EliseSpiderE"); t++) match.Runtime.Tick(0.1);
        TestAssert.False(HasBuff150(elise, "EliseSpiderE"), "back on the ground");
        TestAssert.Equal(null, Clip150(elise, "idle1"), "standing again");
    }

    [Check("scripting.authored150-fiora-strikes-faster-in-burst-of-speed")]
    public static void FioraFastAttack()
    {
        var (match, fiora, _) = Setup150("Fiora", 3000.0);
        using var __ = match;
        match.Runtime.Tick(0.6);
        for (var pass = 0; pass < 2; pass++)
        {
            TestAssert.Equal(null, Clip150(fiora, "attack1"), "her own strike");
            fiora.SpellCooldowns[2] = 0.0;
            fiora.Mana = fiora.MaxMana;
            TestAssert.True(Cast150(match, fiora, 2, fiora.Position), "Burst of Speed");
            match.Runtime.Tick(0.6);
            TestAssert.True(HasBuff150(fiora, "FioraFlurry"), "the burst is on");
            TestAssert.Equal("Attack1_fast", Clip150(fiora, "attack1"), "the fast strike");
            TestAssert.Equal(0, ClipPackets150(match, 1.0), "sent once, not on every pass");
            for (var t = 0; t < 100 && HasBuff150(fiora, "FioraFlurry"); t++) match.Runtime.Tick(0.1);
            match.Runtime.Tick(0.3);
            TestAssert.Equal(null, Clip150(fiora, "attack1"), "her own strike once it is over");
            if (pass == 0) DieAndReturn150(match, fiora);
        }
    }

    [Check("scripting.authored150-rageborn-mundo-runs-wild-in-sadism")]
    public static void MundoRun()
    {
        foreach (var skin in new[] { 0, 5, 6 })
        {
            var (match, mundo, _) = Setup150("DrMundo", 3000.0);
            using var __ = match;
            mundo.SkinId = skin;
            TestAssert.True(Cast150(match, mundo, 3, mundo.Position, mundo), "Sadism");
            match.Runtime.Tick(0.6);
            TestAssert.True(HasBuff150(mundo, "Sadism"), "the buff is on");
            TestAssert.Equal(skin == 6 ? "Run2" : null, Clip150(mundo, "run"), $"skin {skin}: the run in Sadism");
            match.Runtime.Tick(12.0);
            TestAssert.False(HasBuff150(mundo, "Sadism"), "the buff is over");
            TestAssert.Equal(null, Clip150(mundo, "run"), $"skin {skin}: his own run again");
        }
    }
}
