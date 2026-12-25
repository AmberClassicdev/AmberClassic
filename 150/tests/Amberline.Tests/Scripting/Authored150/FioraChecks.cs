using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Fiora plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships her scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts read (FioraQ, FioraRiposte, FioraFlurry, FioraDance) and Duelist's 7 + level over 6 s.
/// </summary>
public static class Authored150FioraChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Fiora", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7500, 7000);
        match.Refill();
        return match;
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    [Check("scripting.authored150-fiora-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Fiora");
        foreach (var name in new[] { "CharScriptFiora", "FioraQ", "FioraQCD", "FioraQLunge", "FioraDuelistHot", "FioraRiposte", "FioraRiposteBuff",
                     "FioraRiposteMissile", "FioraFlurry", "FioraFlurryDummy", "FioraDance", "FioraDanceStatus", "FioraDanceStrike", "FioraDanceTarget" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-fiora-tooltips-show-the-bonus-damage-and-the-regeneration")]
    public static void Tooltips()
    {
        using var match = Arena();
        match.Advance(0.8);
        var duelist = Buff(match.Hero, "FioraDuelist");
        TestAssert.True(duelist is not null, "Duelist is on Fiora");
        TestAssert.Near(7 + match.Hero.Level, duelist!.Payload.TooltipValue1, 1e-3, "Duelist @f1@ = 7 + level");
        var q = match.Hero.ScriptSpellTooltips[0][0];
        var r = match.Hero.ScriptSpellTooltips[3][0];
        TestAssert.True(q > 0, $"Lunge (+@f1@) is not 0 ({q:0.00}), Riposte's attack damage is bonus attack damage");
        TestAssert.Near(q * 1.15 / 0.6, r, 1e-3, $"Blade Waltz (+@f1@) = 1.15 / 0.6 of Lunge's ({r:0.00} against {q:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-fiora-riposte-passive-shows-once-riposte-is-learnt")]
    public static void RipostePassiveShows()
    {
        using var match = new Match("Fiora", foeChampion: "Ezreal");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "FioraRiposteBuff") is null, "no passive before Riposte");
        match.Learn(1);
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "FioraRiposteBuff") is not null, "the passive is in the buff bar once Riposte is learnt");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-fiora-lunge-dashes-hits-and-recasts")]
    public static void Lunge()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Lunge casts");
        // Riot's 1.0.0.150/151 servers: 30 Lunges at 1424 to 2153, stopping 58 to 64 from the target's centre.
        double from = Dist(match.Hero.Position, match.Foe.Position), landed = 0.0;
        for (var elapsed = 1.0 / 30.0; elapsed < 0.8; elapsed += 1.0 / 30.0)
        {
            var before = match.Hero.Position;
            match.Advance(1.0 / 30.0);
            if (Dist(before, match.Hero.Position) > 1.0) landed = elapsed;
        }
        var speed = (from - Dist(match.Hero.Position, match.Foe.Position)) / landed;
        TestAssert.True(speed is > 1400 and < 2160, $"the dash is as fast as Riot's ({speed:0})");
        TestAssert.Near(60, Dist(match.Hero.Position, match.Foe.Position), 6.0, "Fiora stops as far from the foe's centre as Riot's");
        var hits = HitsOn(match, "Foe").Where(hit => hit.Kind == "Spell").ToList();
        TestAssert.True(hits.Count == 1, $"one lunge hit ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(140, hits[0].Raw, 1.0, "140 + 0.6 bonus AD (no bonus) at rank 5");
        TestAssert.True(Buff(match.Hero, "FioraDuelistHot") is not null, "Duelist regenerates");
        TestAssert.True(Buff(match.Hero, "FioraQCD") is not null, "the second lunge waits");
        TestAssert.True(match.Hero.SpellCooldowns[0] < 0.5, $"the slot is ready again ({match.Hero.SpellCooldowns[0]:0.00})");
        match.Foe.Position = new Position2(match.Hero.Position.X + 400, 7000);
        var mana = match.Hero.Mana;
        TestAssert.True(match.Cast(0, match.Foe), "the second lunge casts");
        match.Advance(0.8);
        TestAssert.Equal(2, HitsOn(match, "Foe").Count(hit => hit.Kind == "Spell"), "the second lunge hits");
        TestAssert.Near(mana, match.Hero.Mana, 3.0, "the second lunge costs nothing (regeneration aside)");
        TestAssert.True(match.Hero.SpellCooldowns[0] > 6.5, $"the full rank 5 cooldown (8 s) starts ({match.Hero.SpellCooldowns[0]:0.0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    /// <summary>
    /// Lunges of Riot's 1.0.0.152 replays on Summoner's Rift (start, target, landing): through a wall to the usual 60 short of the target, and, when
    /// that point is a wall or a building, to the target's own centre. She used to fall back to her own side of the wall.
    /// </summary>
    [Check("scripting.authored150-fiora-lunge-crosses-walls-as-riots", Serial = true)] // Serial: the match reads the process's map.
    public static void LungeCrossesWalls()
    {
        var paths = GameDataPaths.Default.ForMap(GameMaps.Normal);
        GameData.ConfigureDefault(paths);
        try
        {
            var grid = NavigationGrid.Load(paths);
            foreach (var (from, target, landing) in new (Position2, Position2, Position2)[]
                     {
                         (new(1289, 1857), new(1541, 1316), new(1541, 1317)),
                         (new(10261, 5245), new(10631, 5308), new(10629, 5309)),
                         (new(1959, 7409), new(2348, 7836), new(2309, 7791)),
                         (new(3787, 12869), new(3743, 12569), new(3743, 12569)),
                     })
            {
                using var match = new Match("Fiora", foeChampion: "Ezreal", navigation: grid, mapId: GameMaps.Normal);
                match.Learn(5);
                match.Hero.Position = from;
                match.Foe.Position = target;
                match.Ally.Position = new Position2(target.X + 5, target.Z + 5); // sees the foe behind the wall
                match.Refill();
                match.Advance(0.6);
                var clear = Enumerable.Range(0, 101).All(i => grid.IsMovementWalkable(
                    new Position2(from.X + (target.X - from.X) * i / 100, from.Z + (target.Z - from.Z) * i / 100)));
                TestAssert.True(!clear, $"a wall stands between {from} and {target}");
                TestAssert.True(match.Cast(0, match.Foe), $"Lunge casts from {from}");
                match.Advance(0.9);
                TestAssert.True(Dist(match.Hero.Position, landing) <= 6.0, $"Fiora lands at {match.Hero.Position}, Riot's at {landing}");
                TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => hit.Kind == "Spell"), "the lunge hits");
                TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
            }
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    [Check("scripting.authored150-fiora-riposte-parries-and-reflects")]
    public static void Riposte()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7400, 7000);
        match.Ally.Position = new Position2(3000, 3000); // the foe's only target is Fiora
        TestAssert.True(match.Cast(1, match.Hero), "Riposte casts");
        match.Advance(0.1);
        TestAssert.True(Buff(match.Hero, "FioraRiposte") is not null, "Fiora parries");
        match.Foe.HeroAutoAcquire = true;
        match.Advance(1.4);
        match.Foe.HeroAutoAcquire = false;
        var parried = HitsOn(match, "Fiora").Where(hit => hit.Kind == "Basic").ToList();
        var reflected = HitsOn(match, "Foe");
        TestAssert.True(Buff(match.Hero, "FioraRiposte") is null, $"the parry is spent (on Fiora: {string.Join(" | ", match.Log.Hits)})");
        TestAssert.True(reflected.Count == 1, $"the attacker is struck back ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(260, reflected[0].Raw, 1.0, "260 + 1.0 ability power (none) at rank 5");
        TestAssert.True(parried.Count == 0 || parried[0].Dealt < 1e-6, "the parried attack deals nothing");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-fiora-riposte-parries-large-minions-only")]
    public static void RiposteLargeMinions()
    {
        // 150 tooltip: "Works against champions, monsters, and large minions." A cannon (siege) minion's attack is parried and struck back;
        // a melee minion's attack is not parried and the parry stays up.
        foreach (var (type, parries) in new[] { (MinionType.Siege, true), (MinionType.Melee, false) })
        {
            using var match = Arena();
            match.Foe.Position = new Position2(3000, 3000);
            match.Ally.Position = new Position2(3200, 3000);
            var minion = match.Runtime.Waves!.SpawnFixture(Team.Chaos, type, 0, "C", 0, 0);
            minion.Position = match.Hero.Position + new Position2(150, 0);
            match.Log.Name(minion, "Minion");
            match.Runtime.Delivery.Flush();
            TestAssert.True(match.Cast(1, match.Hero), "Riposte casts");
            match.Advance(1.4);
            var struck = HitsOn(match, "Minion").Where(hit => hit.Kind == "Spell").ToList();
            var landed = HitsOn(match, "Fiora").Where(hit => hit.Dealt > 1e-6).ToList();
            if (parries)
            {
                TestAssert.True(struck.Count == 1, $"the cannon minion is struck back ({string.Join(" | ", match.Log.Hits)})");
                TestAssert.True(landed.Count == 0, $"its attack is parried ({string.Join(" | ", match.Log.Hits)})");
            }
            else
            {
                TestAssert.True(struck.Count == 0, $"the melee minion is not struck back ({string.Join(" | ", match.Log.Hits)})");
                TestAssert.True(landed.Count > 0, $"its attack lands ({string.Join(" | ", match.Log.Hits)})");
                TestAssert.True(Buff(match.Hero, "FioraRiposte") is not null, "the parry is still up");
            }
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("scripting.authored150-fiora-riposte-passive-attack-damage")]
    public static void RipostePassive()
    {
        using var match = Arena(rank: 0);
        match.Advance(0.5);
        var before = match.Hero.AttackDamage;
        match.Learn(5);
        match.Advance(0.5);
        TestAssert.Near(before + 35, match.Hero.AttackDamage, 0.5, "Riposte rank 5 adds 35 attack damage");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-fiora-burst-of-speed-attack-and-move-speed")]
    public static void BurstOfSpeed()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7100, 7000);
        match.Advance(0.3);
        var baseAttack = match.Hero.AttackSpeedMod;
        var baseSpeed = match.Hero.Speed;
        TestAssert.True(match.Cast(2, match.Hero), "Burst of Speed casts");
        match.Hero.HeroAutoAcquire = true;
        match.Advance(2.0);
        TestAssert.True(match.Hero.AttackSpeedMod > baseAttack + 1.0, $"attack speed +120% ({baseAttack:0.00} -> {match.Hero.AttackSpeedMod:0.00})");
        TestAssert.True(Buff(match.Hero, "FioraFlurryDummy") is not null, "landed attacks stack movement speed");
        TestAssert.True(match.Hero.Speed > baseSpeed * 1.14, $"movement speed rises ({baseSpeed:0} -> {match.Hero.Speed:0})");
        TestAssert.True(match.Hero.Speed < baseSpeed * 1.46, $"at most three stacks of 15% ({baseSpeed:0} -> {match.Hero.Speed:0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-fiora-blade-waltz-strikes-five-times")]
    public static void BladeWaltz()
    {
        using var match = Arena(rank: 3);
        match.Foe.Position = new Position2(7300, 7000);
        TestAssert.True(match.Cast(3, match.Foe), "Blade Waltz casts");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "FioraDanceStatus") is not null, "Fiora is dancing");
        match.Advance(3.0);
        var strikes = HitsOn(match, "Foe"); // Fiora cannot attack while she dances: every hit is a strike
        TestAssert.True(strikes.Count == 5, $"five strikes on the only enemy ({string.Join(" | ", match.Log.Hits)})");
        const double first = 500 + 1.15 * 25; // her only bonus attack damage is Riposte's passive, 25 at rank 3
        TestAssert.Near(first, strikes[0].Raw, 1.0, "the first strike deals 500 + 1.15 bonus AD at rank 3");
        TestAssert.Near(first / 4, strikes[1].Raw, 1.0, "a repeat strike deals 25%");
        TestAssert.True(Buff(match.Hero, "FioraDanceStatus") is null, "the dance is over");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-fiora-lunge-and-blade-waltz-play-their-clips")]
    public static void ClipsArePlayed()
    {
        // Lunge plays spell1 unlocked over 0.4 s and no stop follows it (Riot's 1.0.0.150/151 servers, 80 of 80 Lunges); Blade Waltz plays
        // Spell4a to Spell4e, one for each strike. The clips are those of the 150 animation file.
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Lunge casts");
        match.Advance(1.0);
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Fiora spell1", StringComparison.Ordinal)), "the dash plays spell1 (Riot spelling, 1.0.0.150 replays)");
        TestAssert.True(!match.Log.Animations.Any(line => line.Contains("stop Fiora", StringComparison.Ordinal)), "no stop cuts the clip when the dash ends");
        TestAssert.True(Buff(match.Hero, "FioraDuelistHotParticle") is not null, "Duelist's heal shows on Fiora");
        match.Refill();
        // Each strike is a cast of FioraDanceStrike (0xBE in the 132 numbering), whose record plays Spell4a; the second to fifth then play
        // Spell4b to Spell4e.
        var foes = Observe(match, match.Foe.Team, match.Foe);
        var since = match.Now;
        TestAssert.True(match.Cast(3, match.Foe), "Blade Waltz casts");
        match.Advance(3.0);
        var hash = BitConverter.GetBytes(Amberline.Simulation.Spells.SpellSystem.ProtocolHash("FioraDanceStrike"));
        var strikeCasts = ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)((dynamic)foes).Packets)
            .Count(entry => entry.At >= since && entry.Packet.Plaintext.Span[0] == 0xBE && entry.Packet.Plaintext.Span.IndexOf(hash) >= 0);
        TestAssert.Equal(5, strikeCasts, "the enemy's client is sent five casts of FioraDanceStrike");
        foreach (var clip in new[] { "Spell4b", "Spell4c", "Spell4d", "Spell4e" })
            TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Fiora " + clip, StringComparison.Ordinal)), $"a strike plays {clip}");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }
}
