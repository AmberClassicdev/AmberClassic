using Amberline.Core;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Darius plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships his scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts carry (DariusCleave, DariusNoxianTacticsONH, DariusAxeGrabCone, DariusExecute).
/// </summary>
public static class Authored150DariusChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Darius", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Refill();
        return match;
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    [Check("scripting.authored150-darius-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Darius");
        foreach (var name in new[] { "CharScriptDarius", "DariusCleave", "DariusNoxianTacticsONH", "DariusNoxianTacticsONHAttack", "DariusAxeGrabCone",
                     "DariusExecute", "DariusHemo", "DariusHemoInternal", "DariusNoxianTacticsSlow", "DariusAxeGrabArmorPen", "DariusExecuteReset" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-darius-tooltips-show-the-maximum-guillotine")]
    public static void Tooltips()
    {
        using var match = Arena();
        match.Advance(0.8);
        var r = match.Hero.ScriptSpellTooltips[3];
        TestAssert.Near(0, r[0], 1e-3, "Guillotine (+@f1@) is 0.75 bonus AD, none without an item");
        TestAssert.Near(680, r[2], 1e-3, "@f3@ is the maximum: (340 + bonus) doubled by five stacks of Hemorrhage (Riot's series is 2 x (base + f1))");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-honed-blade-shows-once-apprehend-is-learnt")]
    public static void HonedBlade()
    {
        using var match = new Match("Darius", foeChampion: "Ezreal");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "DariusAxeGrabArmorPen") is null, "no armor penetration before Apprehend");
        match.Learn(1);
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "DariusAxeGrabArmorPen") is not null, "Honed Blade is in the buff bar once Apprehend is learnt");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    /// <summary>
    /// A stack that comes after the bleed's 5.1 s ran out but before the holder's pass takes it off raises the count: Riot's 150/151 servers sent
    /// the count 1 to 2 in 15 of 17 such cases. It used to start again at one stack.
    /// </summary>
    [Check("scripting.authored150-darius-hemorrhage-met-between-its-end-and-the-pass-keeps-its-stacks")]
    public static void HemorrhageMetBeforeThePass()
    {
        using var match = Arena();
        match.Advance(0.5);
        BbBuffRequest Bleed() => new(match.Foe, match.Hero, "DariusHemo", (int)BbBuffAddType.BUFF_STACKS_AND_RENEWS,
            (int)BbBuffType.BUFF_Damage, 5, 5.1, 0.0, false, new BbTable());
        match.Module.Buffs!.Add(Bleed());
        for (var step = 0; step < 200 && Buff(match.Foe, "DariusHemo") is { ExpiresAt: > 0.0 }; step++) match.Advance(1.0 / 30.0);
        TestAssert.True(Buff(match.Foe, "DariusHemo") is { ExpiresAt: <= 0.0 }, "the bleed ran out and waits for its holder's pass");
        match.Module.Buffs!.Add(Bleed());
        TestAssert.Equal(2, Buff(match.Foe, "DariusHemo")!.Stacks, "the new stack adds to the one that waits");
        TestAssert.Near(5.1, Buff(match.Foe, "DariusHemo")!.ExpiresAt, 1e-6, "and starts the timer again");
        match.Advance(5.5);
        TestAssert.True(Buff(match.Foe, "DariusHemo") is null, "both end 5.1 s later");
    }

    [Check("scripting.authored150-darius-decimate-blade-hits-harder-and-bleeds")]
    public static void DecimateBlade()
    {
        using var match = Arena();
        var bonus = 0.0; // no item: no bonus attack damage
        TestAssert.True(match.Cast(0, match.Foe), "Decimate casts");
        match.Advance(1.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, "the foe 300 away is hit");
        TestAssert.Near((210 + 0.7 * bonus) * 1.5, hits[0].Raw, 1.0, "the blade (beyond 270) deals 150% of 210 + 0.7 bonus AD");
        TestAssert.True(Buff(match.Foe, "DariusHemo") is not null, "the foe bleeds");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-decimate-handle-hits-normal-damage")]
    public static void DecimateHandle()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7150, 7000);
        var bonus = 0.0; // no item: no bonus attack damage
        TestAssert.True(match.Cast(0, match.Foe), "Decimate casts");
        match.Advance(1.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, "the foe 150 away is hit");
        TestAssert.Near(210 + 0.7 * bonus, hits[0].Raw, 1.0, "the handle deals 210 + 0.7 bonus AD");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-hemorrhage-stacks-and-ticks")]
    public static void HemorrhageTicks()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7100, 7000);
        match.Hero.HeroAutoAcquire = true;
        match.Advance(6.0);
        var bleed = match.Log.Hits.Where(line => line.Contains("->Foe ", StringComparison.Ordinal) && line.Contains("periodic=True", StringComparison.Ordinal)).ToList();
        TestAssert.True(Buff(match.Foe, "DariusHemo") is not null, "the attacks leave Hemorrhage");
        TestAssert.True(bleed.Count >= 3, $"the bleed ticks ({bleed.Count} periodic hits; all: {string.Join(" | ", match.Log.Hits)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-hemorrhage-one-stack-four-ticks")]
    public static void HemorrhageOneStackFourTicks()
    {
        // Riot's 1.0.0.150/151 replays: one application bleeds in 4 equal ticks, three 1.25 s apart (1.3 s on the wire) and the
        // fourth when the 5.1 s DariusHemo ends.
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Decimate casts");
        match.Advance(0.5);
        var blade = HitsOn(match, "Foe").First(hit => hit.Raw > 100);
        match.Advance(6.5);
        var bleed = match.Log.Hits.Where(line => line.Contains("->Foe ", StringComparison.Ordinal) && line.Contains("periodic=True", StringComparison.Ordinal)).ToList();
        var ticks = HitsOn(match, "Foe").Where(hit => hit.At > blade.At && hit.Raw < 100).ToList();
        TestAssert.Equal(4, bleed.Count, $"four ticks ({string.Join(" | ", bleed)})");
        TestAssert.Equal(4, ticks.Count, "four bleed hits");
        foreach (var tick in ticks) TestAssert.Near(ticks[0].Raw, tick.Raw, 0.01, "equal ticks");
        for (var i = 1; i < 3; i++) TestAssert.True(ticks[i].At - ticks[i - 1].At >= 1.25 - 1.0 / 30 - 1e-6, $"1.25 s apart (to a frame) ({ticks[i].At - ticks[i - 1].At:0.00})");
        TestAssert.True(ticks[3].At - blade.At >= 5.1 - 0.05 && ticks[3].At - blade.At < 5.5, $"the last tick when the bleed ends ({ticks[3].At - blade.At:0.00} s)");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-crippling-strike-empowers-and-slows")]
    public static void CripplingStrike()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7100, 7000);
        TestAssert.True(match.Cast(1, match.Hero), "Crippling Strike casts");
        match.Advance(0.1);
        TestAssert.True(Buff(match.Hero, "DariusNoxianTacticsONH") is not null, "the empowered attack waits");
        match.Hero.HeroAutoAcquire = true;
        match.Advance(2.0);
        TestAssert.True(Buff(match.Foe, "DariusNoxianTacticsSlow") is not null, "the foe is slowed");
        TestAssert.True(Buff(match.Hero, "DariusNoxianTacticsONH") is null, "the buff is spent");
        var first = HitsOn(match, "Foe").First();
        TestAssert.Near(2.0 * match.Hero.AttackDamage, first.Raw, 2.0, "the attack deals 200% attack damage at rank 5");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-apprehend-pulls-the-cone")]
    public static void Apprehend()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7500, 7000);
        var before = Dist(match.Hero.Position, match.Foe.Position);
        TestAssert.True(match.Cast(2, match.Foe), "Apprehend casts");
        match.Advance(1.5);
        var after = Dist(match.Hero.Position, match.Foe.Position);
        TestAssert.True(after < before - 200, $"the foe is pulled in ({before:0} -> {after:0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    // Riot's 1.0.0.150/151 servers (276 pulls): the pull lands 50 from Darius, then a bump hops the unit away from him, keeping its facing:
    // a champion 30 units in 0.375 s (gravity 21), any other unit 120 in 0.5 s (gravity 15). The stun (the buff) ends when the bump lands.
    [Check("scripting.authored150-darius-apprehend-bumps-a-champion-away-after-the-pull")]
    public static void ApprehendBumpsChampion()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(2, match.Foe), "Apprehend casts");
        var closest = double.MaxValue;
        var stunnedAtClosest = false;
        var released = -1.0;
        for (var step = 0; step < 45; step++)
        {
            match.Advance(1.0 / 30);
            var d = Dist(match.Hero.Position, match.Foe.Position);
            if (d < closest) { closest = d; stunnedAtClosest = Buff(match.Foe, "DariusAxeGrabCone") is not null; }
            if (released < 0 && closest < 100 && Buff(match.Foe, "DariusAxeGrabCone") is null) released = step / 30.0;
        }
        var after = Dist(match.Hero.Position, match.Foe.Position);
        TestAssert.Near(50, closest, 6, "the pull lands 50 from Darius");
        TestAssert.True(stunnedAtClosest, "still held when the pull lands");
        TestAssert.Near(80, after, 6, $"the bump hops the champion 30 further ({after:0})");
        TestAssert.True(released > 0.6 && released < 1.0, $"released when the bump lands, not at the pull's end ({released:0.00} s)");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-apprehend-bumps-a-minion-further")]
    public static void ApprehendBumpsMinion()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(6500, 7000);
        var minion = LaneMinion(match, new Position2(7350, 7000));
        minion.MaxHealth = minion.Health = 5000;
        TestAssert.True(match.Cast(2, minion, at: minion.Position), "Apprehend casts");
        match.Advance(1.5);
        var after = Dist(match.Hero.Position, minion.Position);
        TestAssert.Near(170, after, 8, $"the bump hops the minion 120 beyond the pull's 50 ({after:0})");
        TestAssert.True(Buff(minion, "DariusAxeGrabCone") is null, "released");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    // Riot's servers (510 casts of Apprehend, 1.0.0.150 to 154): a unit named by the cast answer's list, the cone at the start of the cast, is pulled
    // wherever it went during the 0.32 s windup (642 of 660); one that walks in during the windup is pulled too. The cone counts the unit's width.
    [Check("scripting.authored150-darius-apprehend-takes-the-units-of-the-start-and-of-the-end")]
    public static void ApprehendTakesStartAndEnd()
    {
        static Position2 At(double distance, double degrees) =>
            new(7000 + distance * Math.Cos(degrees * Math.PI / 180), 7000 + distance * Math.Sin(degrees * Math.PI / 180));
        var aim = new Position2(7391, 7000);
        foreach (var (what, press, end, pulled) in new[]
                 {
                     ("inside, walks out of the reach", At(540, 0), At(660, 0), true),
                     ("inside, walks out of the side", At(300, 15), At(320, 38), true),
                     ("centre just outside the side, body inside", At(300, 28), At(300, 28), true),
                     ("walks in from too far", At(660, 0), At(545, 0), true),
                     ("beside the cone all along", At(300, 42), At(300, 42), false),
                     ("too far all along", At(660, 0), At(660, 0), false),
                     ("behind him", At(200, 180), At(200, 180), false),
                 })
        {
            using var match = Arena();
            match.Foe.Position = press;
            var minion = LaneMinion(match, new Position2(press.X, press.Z));
            minion.MaxHealth = minion.Health = 5000;
            TestAssert.True(match.Cast(2, at: aim), $"{what}: Apprehend casts");
            match.Advance(0.1);
            match.Foe.Position = end;
            minion.Position = end;
            var (foe, creep) = (0, 0);
            for (var step = 0; step < 30; step++)
            {
                match.Advance(1.0 / 30);
                if (Buff(match.Foe, "DariusAxeGrabCone") is not null) foe++;
                if (Buff(minion, "DariusAxeGrabCone") is not null) creep++;
            }
            TestAssert.Equal(pulled, foe > 0, $"{what}: the champion is {(pulled ? "" : "not ")}pulled");
            TestAssert.Equal(pulled, creep > 0, $"{what}: the minion is {(pulled ? "" : "not ")}pulled");
            if (pulled) TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 130, $"{what}: the champion ends at Darius's feet");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("scripting.authored150-darius-guillotine-true-damage-grows-with-stacks")]
    public static void Guillotine()
    {
        using var match = Arena(rank: 3);
        match.Foe.Position = new Position2(7200, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "Decimate casts, one stack");
        match.Advance(1.0);
        match.Refill();
        var bonus = 0.0; // no item: no bonus attack damage
        TestAssert.True(match.Cast(3, match.Foe), "Noxian Guillotine casts");
        match.Advance(1.0);
        var cut = HitsOn(match, "Foe").Where(hit => hit.Kind == "Spell").ToList();
        TestAssert.True(cut.Count == 1, $"one guillotine hit ({string.Join(" | ", match.Log.Hits)}; casts {string.Join(",", match.Log.Casts.Select(c => c.ToString()))})");
        var last = cut[0];
        TestAssert.Near((340 + 0.75 * bonus) * 1.2, last.Raw, 1.0, $"340 + 0.75 bonus AD, 20% more for one stack ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(last.Raw, last.Dealt, 0.5, "true damage: no mitigation");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-darius-crippling-strike-cooldown-shorter-per-bleed-stack")]
    public static void CripplingStrikeRefund()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7100, 7000);
        TestAssert.True(match.Cast(1, match.Hero), "Crippling Strike casts");
        match.Hero.HeroAutoAcquire = true;
        match.Advance(2.0);
        match.Hero.HeroAutoAcquire = false;
        var withStack = match.Hero.SpellCooldowns[1];
        TestAssert.True(Buff(match.Hero, "DariusNoxianTacticsONH") is null, "the buff is spent");
        TestAssert.True(withStack < 8 - 0.5, $"the 8 s base cooldown is at least 1 s shorter for the bleed on the target ({withStack:0.00})");
        TestAssert.True(Buff(match.Foe, "DariusNoxianTacticsSlow") is not null, "the foe is slowed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}
