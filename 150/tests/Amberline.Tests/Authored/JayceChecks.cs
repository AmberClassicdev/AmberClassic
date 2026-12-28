using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Jayce's 1.0.0.150 kit as written in 150/scripts. Expected numbers are read from the player's spell data, as the scripts read
/// them; the cannon's +375 range and Hyper Charge's +300% attack speed, the gate's 600-wide line and
/// the stance animations are the scripts' own choices (RiotZed public source).
/// </summary>
public static class JayceChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);

    private static Match Arena(int rank = 1)
    {
        var match = new Match("Jayce", foeChampion: "Orianna");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7150, 7000);
        match.Foe.Armor = 0.0;
        match.Foe.SpellBlock = 0.0;
        return match;
    }

    private static string[] Spells(Match match) => Enumerable.Range(0, 4).Select(slot => match.Module.SpellName(match.Hero, slot)).ToArray();

    private static string Slots(Match match) => match.Hero.AttackSlots150 is { } slots ? $"{string.Join(",", slots.Normal)}/{slots.Critical}" : "none";

    private static void ToCannon(Match match)
    {
        TestAssert.True(match.Cast(3), "Transform casts");
        match.Advance(0.5);
    }

    [Check("authored150.jayce-starts-in-hammer-stance-and-transform-swaps-the-four-spells")]
    public static void Transform()
    {
        using var match = Arena();
        match.Advance(0.2);
        TestAssert.Equal("JayceToTheSkies,JayceStaticField,JayceThunderingBlow,JayceStanceHtG", string.Join(",", Spells(match)), "hammer spells");
        TestAssert.Equal("0,1/4", Slots(match), "hammer swings from the start");
        TestAssert.True(Buff(match.Hero, "JayceStanceHammer") is not null, $"hammer stance buff ({Names(match.Hero)})");
        var meleeRange = match.Hero.AttackRange;
        ToCannon(match);
        TestAssert.Equal("JayceShockBlast,JayceHyperCharge,JayceAccelerationGate,JayceStanceGtH", string.Join(",", Spells(match)), "cannon spells");
        TestAssert.True(Buff(match.Hero, "JayceStanceGun") is not null && Buff(match.Hero, "JayceStanceHammer") is null, "the stance buffs swap");
        TestAssert.Near(meleeRange + 375, match.Hero.AttackRange, 1, "the cannon adds 375 attack range");
        TestAssert.True(Buff(match.Hero, "JaycePassiveRangedAttack") is not null, "the next cannon attack is charged");
        TestAssert.Equal("2,3/7", Slots(match), "cannon swings: ExtraAttack2/3, crits ExtraCritAttack1");
        TestAssert.True(match.Hero.MissileSpeed > 0, $"cannon swings fly a missile ({match.Hero.MissileSpeed})");
        TestAssert.Equal(2, Amberline.Simulation.Combat.AttackSlots150.Slot(match.Hero, Amberline.Simulation.Combat.BasicAttackOutcome.Normal, 0), "the 0x0D slot of a normal swing");
        TestAssert.Equal(7, Amberline.Simulation.Combat.AttackSlots150.Slot(match.Hero, Amberline.Simulation.Combat.BasicAttackOutcome.Critical, 0), "and of a crit");
        TestAssert.Equal("JaycePassiveRangedAttack", match.Hero.ScriptAttackOverride?.SpellName, "the charged shot is an attack override");
        TestAssert.Equal("ranged_run", match.Hero.ScriptAnimationOverrides.GetValueOrDefault("run"), "cannon run animation");
        TestAssert.Equal("ranged_idle1", match.Hero.ScriptAnimationOverrides.GetValueOrDefault("idle1"), "cannon idle animation");
        TestAssert.True(match.Hero.SpellCooldowns[3] > 5, $"Transform has its cooldown ({match.Hero.SpellCooldowns[3]})");
        match.Advance(6.0);
        TestAssert.True(match.Cast(3), "Transform back");
        match.Advance(0.5);
        TestAssert.Equal("JayceToTheSkies,JayceStaticField,JayceThunderingBlow,JayceStanceHtG", string.Join(",", Spells(match)), "hammer spells again");
        TestAssert.True(Buff(match.Hero, "JaycePassiveMeleeAttack") is not null, "the next hammer attack is charged");
        TestAssert.Near(meleeRange, match.Hero.AttackRange, 1, "melee range again");
        TestAssert.Equal("0,1/4", Slots(match), "hammer swings: base attacks and CritAttack");
        // The charged hammer attack is the cast spell JaycePassiveMeleeAttack while the charge waits (Riot's 1.0.0.151 server: cast slot 44).
        TestAssert.Equal("JaycePassiveMeleeAttack", match.Hero.ScriptAttackOverride?.SpellName, "the charged hammer attack is its own spell");
        TestAssert.Equal(0, match.Hero.ScriptAnimationOverrides.Count, "the hammer's own animations");
    }

    [Check("authored150.jayce-keeps-each-forms-cooldowns-while-in-the-other-form")]
    public static void CooldownBank()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(2, match.Foe), "Thundering Blow casts");
        match.Advance(0.5);
        var left = match.Hero.SpellCooldowns[2];
        TestAssert.True(left > 10, $"Thundering Blow is on cooldown ({left})");
        ToCannon(match);
        TestAssert.True(match.Hero.SpellCooldowns[2] < 0.01, $"Acceleration Gate starts ready ({match.Hero.SpellCooldowns[2]})");
        match.Advance(6.0);
        match.Refill();
        TestAssert.True(match.Cast(3), "Transform back");
        match.Advance(0.5);
        TestAssert.Near(left - 7.0, match.Hero.SpellCooldowns[2], 0.3, "Thundering Blow's cooldown kept running while in cannon form");
    }

    [Check("authored150.jayce-cannon-attacks-hit-at-range-and-the-first-shreds-armor")]
    public static void CannonAttack()
    {
        using var match = Arena();
        ToCannon(match);
        match.Foe.Position = new Position2(7450, 7000);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued at 450");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, $"the cannon attack lands ({hits.Count} hits)");
        TestAssert.True(hits[0].Raw > 0 && hits[0].Dealt > 0, $"and deals damage ({hits[0].Dealt})");
        TestAssert.True(Buff(match.Foe, "JaycePassiveDebuff") is not null, $"the charged shot shreds ({Names(match.Foe)})");
        TestAssert.True(Buff(match.Hero, "JaycePassiveRangedAttack") is null, "the charge is spent");
    }

    [Check("authored150.jayce-every-cannon-attack-lands-when-its-shot-arrives")]
    public static void CannonAttacksFly()
    {
        // A player's report of 27 December 2026: the damage came as the shot left. Only the charged shot after the transform flew; once an attack
        // override ended (that charge, then Hyper Charge) the next shots took the hammer's record, which flies nothing.
        var plain = GameData.Default.Spell("JayceRangedAttack").MissileSpeed;
        TestAssert.True(plain > 0.0, "the cannon's attack has a missile speed");
        using var match = Arena();
        match.Foe.MaxHealth = match.Foe.Health = 50000.0;
        void Shot(string who, double speed, double at)
        {
            match.Foe.Position = new Position2(match.Hero.Position.X + at, match.Hero.Position.Z);
            match.Hero.AttackCooldown = 0.0;
            var before = HitsOn(match, "Foe").Count(hit => hit.Kind == "Basic");
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe, new AttackRolls(1.0, 1.0, 1.0)), who + " starts");
            var queued = match.Runtime.Combat.PendingHits.Single(hit => hit.SourceNetId == match.Hero.NetId);
            TestAssert.Equal(speed, queued.MissileSpeed, who + ": missile speed");
            var due = queued.WindupRemaining + (speed > 0.0 ? at / speed : 0.0);
            var waited = 0.0;
            for (; waited < 2.0 && HitsOn(match, "Foe").Count(hit => hit.Kind == "Basic") == before; waited += Step) match.Advance(Step);
            TestAssert.Near(due, waited, 2.5 * Step, $"{who}: the hit waits for the shot, {at} away");
            match.Advance(0.2);
        }
        ToCannon(match);
        Shot("the charged shot", GameData.Default.Spell("JaycePassiveRangedAttack").MissileSpeed, 500.0);
        Shot("a plain shot after the charge", plain, 500.0);
        Shot("a plain shot from close", plain, 200.0);
        TestAssert.True(match.Cast(1), "Hyper Charge casts");
        match.Advance(0.2);
        for (var shot = 1; shot <= 3; shot++)
            Shot($"Hyper Charge's shot {shot}", GameData.Default.Spell("JayceHyperChargeRangedAttack").MissileSpeed, 500.0);
        Shot("a plain shot after Hyper Charge", plain, 500.0);
        match.Advance(6.0);
        match.Refill();
        TestAssert.True(match.Cast(3), "Transform back");
        match.Advance(0.5);
        Shot("the charged hammer attack", 0.0, 120.0);
        Shot("a hammer attack", 0.0, 120.0);
        match.Advance(6.0);
        match.Refill();
        ToCannon(match);
        Shot("the charged shot of the next transform", GameData.Default.Spell("JaycePassiveRangedAttack").MissileSpeed, 500.0);
        Shot("and the plain shot after it", plain, 500.0);
    }

    [Check("authored150.jayce-to-the-skies-leaps-to-the-target-and-damages-and-slows-around-it")]
    public static void ToTheSkies()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7500, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "To the Skies casts");
        match.Advance(1.5);
        // Riot's 1.0.0.150/151 replays: he stops 50 before the two bodies touch.
        TestAssert.Near(7500.0 - 50.0 - match.Hero.CombatRadius - match.Foe.CombatRadius, match.Hero.Position.X, 4.0, "Jayce lands by the target");
        TestAssert.Near(Effect("JayceToTheSkies", 1, 1), HitsOn(match, "Foe").Single().Dealt, 0.05, "Effect1 physical damage, no bonus AD");
        TestAssert.True(Buff(match.Foe, "JayceSlow") is not null, "the target is slowed");
    }

    [Check("authored150.jayce-to-the-skies-hits-its-target-once-even-when-it-walks-out-of-the-landing-area")]
    public static void ToTheSkiesFollowsItsTarget()
    {
        // Riot's replays of 1.0.0.146 to 152: the target of the leap is hit up to 412 from Jayce as he lands, the others only around him.
        foreach (var (cast, end, hit) in new[] { (500.0, 690.0, true), (250.0, 250.0, true), (250.0, 400.0, true), (150.0, 150.0, true), (500.0, 1000.0, false) })
        {
            using var match = Arena();
            match.Foe.Position = new Position2(7000 + cast, 7000);
            TestAssert.True(match.Cast(0, match.Foe), "To the Skies casts");
            match.Advance(0.2);
            match.Foe.Position = new Position2(7000 + end, 7000);
            match.Advance(1.0);
            var who = $"target at {cast} at the cast, {end} at the landing";
            var hits = HitsOn(match, "Foe");
            TestAssert.Equal(hit ? 1 : 0, hits.Count, who);
            if (hit) TestAssert.Near(Effect("JayceToTheSkies", 1, 1), hits[0].Dealt, 0.05, who + ": Effect1 physical damage");
            TestAssert.Equal(hit, Buff(match.Foe, "JayceSlow") is not null, who + ": slow");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("authored150.jayce-to-the-skies-hits-everything-around-the-point-he-leapt-at")]
    public static void ToTheSkiesArea()
    {
        // Riot's replays of 1.0.0.146 to 152: 275 around the point where the target stood at the cast, not around Jayce, who stops short of it. A
        // player's report of 25 December 2026: the hammer Q "only damages the target you select".
        foreach (var (x, z, hit) in new[] { (7500.0, 7000.0 + 100, true), (7500.0 + 200, 7000.0, true), (7500.0, 7000.0 - 260, true), (7500.0 - 260, 7000.0, true),
                     (7500.0 + 300, 7000.0, false), (7500.0 - 400, 7000.0, false) })
        {
            using var match = Arena();
            match.Foe.Position = new Position2(7500, 7000);
            match.FarFoe.Position = new Position2(x, z);
            match.FarFoe.Armor = 0.0;
            TestAssert.True(match.Cast(0, match.Foe), "To the Skies casts");
            match.Advance(0.7);
            var who = $"an enemy at {x - 7500},{z - 7000} from the target";
            TestAssert.Equal(1, HitsOn(match, "Foe").Count, who + ": the target is hit once");
            var hits = HitsOn(match, "FarFoe");
            TestAssert.Equal(hit ? 1 : 0, hits.Count, who);
            if (hit) TestAssert.Near(Effect("JayceToTheSkies", 1, 1), hits[0].Raw, 0.05, who + ": Effect1 physical damage");
            TestAssert.Equal(hit, Buff(match.FarFoe, "JayceSlow") is not null, who + ": slow");
        }
    }

    [Check("authored150.jayce-lightning-field-deals-its-total-over-the-duration")]
    public static void LightningField()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(1), "Lightning Field casts");
        match.Advance(5.0);
        var total = HitsOn(match, "Foe").Where(hit => hit.Kind.StartsWith("Spell")).Sum(hit => hit.Dealt);
        var full = Effect("JayceStaticField", 4, 1);
        TestAssert.True(total >= full - 0.1 && total <= full * 9.0 / 8.0 + 0.1, $"about Effect4 in total ({total} for {full})");
    }

    [Check("authored150.jayce-thundering-blow-damages-a-share-of-max-health-and-knocks-back")]
    public static void ThunderingBlow()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(2, match.Foe), "Thundering Blow casts");
        match.Advance(1.0);
        var expected = Effect("JayceThunderingBlow", 4, 1) / 100.0 * match.Foe.MaxHealth;
        TestAssert.Near(expected, HitsOn(match, "Foe").Single().Dealt, 0.5, "Effect4 percent of max health");
        TestAssert.True(match.Foe.Position.X > 7500, $"the target is pushed away ({match.Foe.Position.X})");
        // Riot's 151 server (46 knockbacks): the target ends 600 from Jayce's centre (owner, 20 December 2026: it went a bit too far).
        var gap = Math.Sqrt(Math.Pow(match.Foe.Position.X - match.Hero.Position.X, 2) + Math.Pow(match.Foe.Position.Z - match.Hero.Position.Z, 2));
        TestAssert.Near(600.0, gap, 15.0, "the target ends 600 from Jayce, centre to centre");
    }

    [Check("authored150.jayce-shock-blast-explodes-on-the-first-enemy")]
    public static void ShockBlast()
    {
        using var match = Arena();
        ToCannon(match);
        match.Foe.Position = new Position2(7600, 7000);
        TestAssert.True(match.Cast(0, at: new Position2(8500, 7000)), "Shock Blast casts");
        match.Advance(1.5);
        TestAssert.Near(Effect("JayceShockBlast", 2, 1), HitsOn(match, "Foe").Single().Dealt, 0.05, "Effect2 physical damage, no bonus AD");
    }

    [Check("authored150.jayce-shock-blast-gives-sight-where-it-explodes")]
    public static void ShockBlastSight()
    {
        // Riot's replays of 1.0.0.146 to 152: 160 for 1 s at the explosion, 250 for 1.25 s through the gate.
        foreach (var (gate, onFoe) in new[] { (false, false), (false, true), (true, false), (true, true) })
        {
            using var match = Arena();
            ToCannon(match);
            match.Advance(0.5);
            match.Refill();
            match.Foe.Position = onFoe ? new Position2(7900, 7000) : new Position2(3000, 3000);
            match.FarFoe.Position = new Position2(3000, 3000);
            if (gate) TestAssert.True(match.Cast(2, at: new Position2(7400, 7000)), "the gate goes up ahead of him");
            match.Advance(0.3);
            var old = match.Runtime.World.TimedVisionBubbles.Select(bubble => bubble.BubbleId).ToHashSet();
            List<TimedVisionBubble> New() => match.Runtime.World.TimedVisionBubbles.Where(bubble => !old.Contains(bubble.BubbleId)).ToList();
            TestAssert.True(match.Cast(0, at: new Position2(8500, 7000)), "Shock Blast casts");
            var waited = 0.0;
            for (; waited < 2.0 && New().Count == 0; waited += Step) match.Advance(Step);
            var who = $"gate {gate}, on an enemy {onFoe}";
            var sight = New().Single();
            TestAssert.Equal(match.Hero.Team, sight.Team, who + ": Jayce's team");
            TestAssert.Near(gate ? 250.0 : 160.0, sight.Radius, 0.01, who + ": radius");
            // On an enemy the orb is where its step ended, at most one step past him.
            if (onFoe) TestAssert.True(sight.Position.X >= 7900.0 && sight.Position.X < 7980.0, $"{who}: at the orb ({sight.Position.X})");
            else TestAssert.Near(gate ? 8600.0 : 8050.0, sight.Position.X, 2.0, who + ": at the explosion");
            TestAssert.True(!sight.RevealStealth, who + ": no stealth reveal");
            // An enemy 1600 out is past Jayce's own sight: only the explosion shows him.
            if (gate && !onFoe)
            {
                match.FarFoe.Position = new Position2(8600, 7200);
                TestAssert.True(match.Runtime.Spells.CanSeeTarget(match.Hero, match.FarFoe), "seen in the light of the explosion");
            }
            var life = 0.0;
            for (; life < 3.0 && New().Count > 0; life += Step) match.Advance(Step);
            TestAssert.Near(gate ? 1.25 : 1.0, life, 0.07, who + ": duration");
            if (gate && !onFoe) TestAssert.True(!match.Runtime.Spells.CanSeeTarget(match.Hero, match.FarFoe), "and hidden again after it");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, who + ": no script failure");
        }
    }

    [Check("authored150.jayce-shock-blast-explodes-175-around-the-orb-and-250-through-the-gate")]
    public static void ShockBlastArea()
    {
        // Riot's replays of 1.0.0.146 to 152: the circle is centred on the orb where it explodes, on an enemy as at the end of its path.
        foreach (var gate in new[] { false, true })
        foreach (var onFoe in new[] { false, true })
        foreach (var (side, plain) in new[] { (165.0, true), (200.0, false), (240.0, false), (265.0, false) })
        {
            using var match = Arena();
            ToCannon(match);
            match.Advance(0.5);
            match.Refill();
            var end = gate ? 8600.0 : 8050.0;
            // The struck enemy stands 80 beside the orb's line: the explosion stays on the line.
            match.Foe.Position = onFoe ? new Position2(7900, 6920) : new Position2(12000, 12000);
            match.FarFoe.Position = new Position2(onFoe ? 7920 : end, 7000 + side);
            if (gate) TestAssert.True(match.Cast(2, at: new Position2(7400, 7000)), "the gate goes up ahead of him");
            match.Advance(0.3);
            TestAssert.True(match.Cast(0, at: new Position2(8500, 7000)), "Shock Blast casts");
            match.Advance(1.6);
            var who = $"gate {gate}, on an enemy {onFoe}, another {side} beside the orb";
            TestAssert.Equal(plain || gate && side < 250 ? 1 : 0, HitsOn(match, "FarFoe").Count, who);
            TestAssert.Equal(onFoe ? 1 : 0, HitsOn(match, "Foe").Count, who + ": the enemy it touched");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, who + ": no script failure");
        }
    }

    [Check("authored150.jayce-hyper-charge-lowers-attack-damage-for-its-shots")]
    public static void HyperCharge()
    {
        using var match = Arena();
        ToCannon(match);
        match.Foe.Position = new Position2(7400, 7000);
        TestAssert.True(match.Cast(1), "Hyper Charge casts");
        match.Advance(0.2);
        TestAssert.True(Buff(match.Hero, "JayceHyperCharge") is not null, "the buff is on");
        TestAssert.Equal("JayceHyperChargeRangedAttack", match.Hero.ScriptAttackOverride?.SpellName, "Hyper Charge's shots are an attack override");
        // The test match runs one queued attack at a time: each shot is queued after the last one landed.
        for (var shot = 0; shot < 3; shot++)
        {
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), $"attack {shot + 1} queued");
            match.Advance(0.6);
        }
        var basics = HitsOn(match, "Foe").Where(hit => hit.Kind == "Basic").ToList();
        TestAssert.True(basics.Count >= 3, $"three shots land ({basics.Count})");
        var scale = Effect("JayceHyperCharge", 4, 1) / 100.0;
        foreach (var basic in basics.Take(3))
            TestAssert.Near(match.Hero.AttackDamage * scale, basic.Raw, 1.0, "each charged shot deals Effect4 percent of attack damage, the one that ends the buff too");
        TestAssert.True(Buff(match.Hero, "JayceHyperCharge") is null, "the buff ends after Effect1 shots");
        TestAssert.True(match.Hero.ScriptAttackOverride is null, $"and the override with it ({match.Hero.ScriptAttackOverride?.SpellName})");
    }

    [Check("authored150.jayce-shock-blast-through-the-gate-flies-farther-and-hits-harder")]
    public static void GateBoostedOrb()
    {
        using var match = Arena();
        ToCannon(match);
        match.Advance(0.5);
        match.Refill();
        match.Foe.Position = new Position2(8350, 7000);
        TestAssert.True(match.Cast(2, at: new Position2(7400, 7000)), "the gate goes up ahead of him");
        match.Advance(0.3);
        TestAssert.True(match.Cast(0, at: new Position2(8500, 7000)), "Shock Blast through the gate");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        var boosted = Effect("JayceShockBlast", 2, 1) * (1.0 + Effect("JayceAccelerationGate", 4, 1) / 100.0);
        TestAssert.Equal(1, hits.Count, $"one explosion, 1350 out, past the orb's own 1050 ({string.Join(", ", hits)})");
        TestAssert.Near(boosted, hits[0].Raw, 0.05, "Effect2 raised by the gate's Effect4 percent");
    }

    [Check("authored150.jayce-shock-blast-hits-once-just-before-and-just-past-the-gate")]
    public static void OrbNextToTheGate()
    {
        var plain = Effect("JayceShockBlast", 2, 1);
        var boosted = plain * (1.0 + Effect("JayceAccelerationGate", 4, 1) / 100.0);
        // The orb flies 48 units a step: several gates, so that the crossing falls at different points of a step.
        foreach (var gate in new[] { 7380.0, 7393.0, 7406.0, 7419.0 })
        foreach (var from in new[] { -40.0, -25.0, -12.0, -6.0, 6.0, 12.0, 25.0, 40.0 })
        {
            using var match = Arena();
            ToCannon(match);
            TestAssert.True(match.Cast(2, at: new Position2(gate, 7000)), "the gate goes up ahead of him");
            match.Advance(0.5);
            match.Foe.Position = new Position2(gate + from, 7000);
            TestAssert.True(match.Cast(0, at: new Position2(8500, 7000)), "Shock Blast through the gate");
            match.Advance(2.0);
            var hits = HitsOn(match, "Foe");
            TestAssert.Equal(1, hits.Count, $"one hit on an enemy {from} from the gate at {gate}");
            TestAssert.Near(from < 0.0 ? plain : boosted, hits[0].Raw, 0.05, $"the damage of the orb that meets an enemy {from} from the gate at {gate}");
        }
    }

    [Check("authored150.jayce-shock-blast-beside-the-gate-is-not-boosted")]
    public static void OrbBesideGate()
    {
        using var match = Arena();
        ToCannon(match);
        match.Advance(0.5);
        match.Refill();
        match.Foe.Position = new Position2(7600, 7700);
        TestAssert.True(match.Cast(2, at: new Position2(7400, 7000)), "the gate goes up east of him");
        match.Advance(0.3);
        TestAssert.True(match.Cast(0, at: new Position2(7600, 7700)), "Shock Blast to the north-east, past the gate's end");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, $"one explosion ({string.Join(", ", hits)})");
        TestAssert.Near(Effect("JayceShockBlast", 2, 1), hits[0].Raw, 0.05, "plain Effect2");
    }

    [Check("authored150.jayce-acceleration-gate-speeds-him-up")]
    public static void AccelerationGate()
    {
        using var match = Arena();
        ToCannon(match);
        TestAssert.True(match.Cast(2, at: new Position2(7000, 7000)), "the gate is placed under him");
        match.Advance(0.5);
        TestAssert.True(Buff(match.Hero, "JayceAcceleratorChampionBuff") is not null, $"Jayce at the gate gains speed ({Names(match.Hero)})");
    }

    [Check("authored150.jayce-first-hammer-hit-after-transform-adds-magic-damage")]
    public static void HammerCharge()
    {
        using var match = Arena();
        ToCannon(match);
        match.Advance(6.0);
        TestAssert.True(match.Cast(3), "Transform back");
        match.Advance(0.5);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(1.0);
        var bonus = Effect("JayceStanceGtH", 5, 1);
        TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => Math.Abs(hit.Dealt - bonus) < 0.05), $"GtH Effect5 bonus magic damage ({string.Join(", ", HitsOn(match, "Foe"))})");
        TestAssert.True(Buff(match.Hero, "JaycePassiveMeleeAttack") is null, "the charge is spent");
    }
    // The project owner, 20 December 2026 (0.1.17, "Jayce ne veut pas AA après une auto, range et melee"): the charged shot's buff played its _Passive clip
    // locked in OnBuffDeactivate, which holds the owner's CanAttack until an unlock no script sends (BbNativeHandlers.PlayAnimation, batch 911),
    // so Jayce never swung again after the first hit of either form. The clips play unlocked (RiotZed kit.jayce.animation-traffic-416: flags 4).
    private static int SwingsAgainst(Match match, double seconds)
    {
        match.Hero.AttackTarget = match.Foe.NetId;
        var swings = 0;
        var cooldown = match.Hero.AttackCooldown;
        for (var tick = 0; tick < (int)Math.Round(seconds / Step); tick++)
        {
            match.Advance(Step);
            if (match.Hero.AttackCooldown > cooldown + 1e-9) swings++;
            cooldown = match.Hero.AttackCooldown;
        }
        match.Hero.AttackTarget = null;
        return swings;
    }

    [Check("authored150.jayce-keeps-attacking-after-the-charged-hit-in-both-forms")]
    public static void KeepsAttackingAfterChargedHit()
    {
        using var match = Arena();
        match.Foe.MaxHealth = match.Foe.Health = 1e6;
        ToCannon(match);
        match.Foe.Position = new Position2(7400, 7000);
        var cannon = SwingsAgainst(match, 6.0);
        TestAssert.True(Buff(match.Hero, "JaycePassiveRangedAttack") is null, "the cannon charge is spent");
        TestAssert.True(cannon >= 3, $"the cannon keeps swinging after its charged shot ({cannon} swings in 6 s)");
        match.Advance(2.0);
        TestAssert.True(match.Cast(3), "Transform back");
        match.Advance(0.5);
        match.Foe.Position = new Position2(7150, 7000);
        var hammer = SwingsAgainst(match, 6.0);
        TestAssert.True(Buff(match.Hero, "JaycePassiveMeleeAttack") is null, "the hammer charge is spent");
        TestAssert.True(hammer >= 3, $"the hammer keeps swinging after its charged hit ({hammer} swings in 6 s)");
    }

    // Riot's 1.0.0.151 and 152 replays: the shot that puts the debuff on meets the target's full armor, plain or Hyper Charge, and the armor falls at
    // the target's next update. The foe wears Thornmail so its armor comes from its stats, which the debuff's share is taken from.
    [Check("authored150.jayce-the-shot-that-shreds-meets-the-full-armor-and-the-next-ones-the-reduced")]
    public static void ShredStartsAfterItsShot()
    {
        foreach (var hyper in new[] { false, true })
        {
            using var match = new Match("Jayce", foeChampion: "Orianna");
            match.Learn(3);
            match.Foe.Inventory = [new InventorySlot(3075), null, null, null, null, null];
            match.Runtime.HeroStats.Refresh(match.Foe, push: false);
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(7400, 7000);
            match.Advance(0.3);
            ToCannon(match);
            var full = match.Foe.Armor;
            TestAssert.True(full > 100, $"the foe has armor ({full})");
            var shred = Effect("JayceStanceHtG", 2, 3) / 100.0;
            TestAssert.True(shred is > 0 and < 1, $"HtG Effect2 is the shred in percent ({shred})");
            if (hyper) TestAssert.True(match.Cast(1), "Hyper Charge casts");
            match.Hero.AttackTarget = match.Foe.NetId;
            match.Advance(3.0);
            var hits = HitsOn(match, "Foe").Where(hit => hit.Kind == "Basic").ToList();
            TestAssert.True(hits.Count >= 2, $"two shots land ({hits.Count})");
            TestAssert.Near(100 / (100 + full), hits[0].Dealt / hits[0].Raw, 1e-4, $"the first shot meets the full armor (hyper {hyper})");
            TestAssert.Near(100 / (100 + full * (1 - shred)), hits[1].Dealt / hits[1].Raw, 1e-4, $"the second the reduced armor (hyper {hyper})");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("authored150.jayce-hammer-charge-adds-ability-power")]
    public static void HammerChargeAbilityPower()
    {
        using var match = Arena();
        match.Hero.Inventory = [new InventorySlot(1058), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        ToCannon(match);
        match.Advance(6.0);
        TestAssert.True(match.Cast(3), "Transform back");
        match.Advance(0.5);
        TestAssert.True(match.Hero.AbilityPower > 50, $"Jayce has ability power ({match.Hero.AbilityPower})");
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(1.0);
        var procs = HitsOn(match, "Foe").Where(hit => hit.Kind == "Proc").ToList();
        TestAssert.Equal(1, procs.Count, "one bonus hit");
        TestAssert.Near(Effect("JayceStanceGtH", 5, 1) + 0.4 * match.Hero.AbilityPower, procs[0].Raw, 1e-3, "Effect5 and 0.4 of the ability power");
    }

    // In Riot's 1.0.0.151 and 152 replays Sheen's damage is not scaled by Hyper Charge's percentage: 1.0 of the base attack damage on an 85 % shot.
    [Check("authored150.jayce-hyper-charge-does-not-scale-sheen")]
    public static void HyperChargeAndSheen()
    {
        using var match = Arena();
        match.Hero.Inventory = [new InventorySlot(3057), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        match.Advance(0.1);
        ToCannon(match);
        match.Foe.Position = new Position2(7400, 7000);
        TestAssert.True(match.Cast(1), "Hyper Charge casts");
        TestAssert.True(Buff(match.Hero, "Sheen") is not null, $"Sheen is armed ({Names(match.Hero)})");
        match.Hero.AttackTarget = match.Foe.NetId;
        match.Advance(1.0);
        var hits = HitsOn(match, "Foe").Where(hit => hit.Kind == "Basic").ToList();
        TestAssert.True(hits.Count >= 2, $"two shots land ({hits.Count})");
        var scaled = match.Hero.AttackDamage * Effect("JayceHyperCharge", 4, 1) / 100.0;
        TestAssert.Near(scaled + match.Hero.AttackDamage, hits[0].Raw, 0.05, "the first shot adds the whole base attack damage (Sheen gives none itself)");
        TestAssert.Near(scaled, hits[1].Raw, 0.05, "the second has no Sheen");
    }
}
