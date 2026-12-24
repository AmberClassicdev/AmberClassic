using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: a champion's unit-target windup that loses its target frees the hero and tells its client, as Riot's servers did (0x33, 0x39 here:
/// flags 0x05 when the target of a spell without a missile dies, 0x14 at the cast frame when it lives but cannot be seen or aimed at).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private const double LostTargetStep = 1.0 / 30.0;

    [Check("spells-150-garen-r-target-dies-in-the-windup-frees-him-at-once")]
    public static void GarenRTargetDeathFreesHim()
    {
        using var match = LostTargetMatch("Garen", 3, out var hero, out var target, idleEnemy: false);
        LoseTarget(match, target, "death");
        match.Runtime.Tick(LostTargetStep);
        TestAssert.Equal("05", LostTargetStops(match, hero), "the stop leaves with the death");
        TestAssert.Near(0, hero.SpellCooldowns[3], 0, "the cast costs nothing");
        var from = hero.Position;
        match.Move(0, new Position2(6000, 7000));
        for (var i = 0; i < 3; i++) match.Runtime.Tick(LostTargetStep);
        TestAssert.True(hero.Position.X < from.X - 1, "he walks inside the time the windup would have taken");
        for (var i = 0; i < 15; i++) match.Runtime.Tick(LostTargetStep);
        TestAssert.Equal("05", LostTargetStops(match, hero), "one stop only");
    }

    [Check("spells-150-garen-r-target-lost-lets-him-attack-and-walk-on")]
    public static void GarenRTargetLossReturnsTheOrder()
    {
        using (var match = LostTargetMatch("Garen", 3, out _, out var target, idleEnemy: true))
        {
            var near = match.Hero(2);
            var health = near.Health;
            LoseTarget(match, target, "death");
            for (var i = 0; i < 24; i++) match.Runtime.Tick(LostTargetStep);
            TestAssert.True(near.Health < health, "the idle attack is not held for the gesture of a spell that never left");
        }
        using (var match = LostTargetMatch("Garen", 3, out var hero, out var target, idleEnemy: false, walkTo: new Position2(6000, 7000)))
        {
            var from = hero.Position;
            LoseTarget(match, target, "death");
            for (var i = 0; i < 4; i++) match.Runtime.Tick(LostTargetStep);
            TestAssert.True(hero.Position.X < from.X - 1, "the walk the cast had postponed is handed back at the loss");
        }
    }

    [Check("spells-150-target-out-of-sight-or-untargetable-is-lost-at-the-cast-frame")]
    public static void HiddenTargetIsLostAtTheCastFrame()
    {
        // Garen's R has no missile (CastType 0), Annie's Q has one (CastType 1).
        foreach (var (champion, slot, spell) in new[] { ("Garen", 3, "GarenJustice"), ("Annie", 0, "Disintegrate") })
            foreach (var loss in new[] { "untargetable", "untargetable-callback", "stealth", "fog" })
            {
                using var match = LostTargetMatch(champion, slot, out var hero, out var target, idleEnemy: false);
                var (health, mana) = (target.Health, hero.Mana);
                LoseTarget(match, target, loss);
                var windup = (int)Math.Ceiling(GameData.Default.Spell(spell).CastTime / LostTargetStep);
                for (var i = 0; i < windup - 4; i++) match.Runtime.Tick(LostTargetStep);
                TestAssert.Equal("", LostTargetStops(match, hero), $"{champion} {loss}: nothing is decided before the cast frame");
                for (var i = 0; i < 6; i++) match.Runtime.Tick(LostTargetStep);
                TestAssert.Equal("14", LostTargetStops(match, hero), $"{champion} {loss}: the stop comes at the cast frame");
                for (var i = 0; i < 30; i++) match.Runtime.Tick(LostTargetStep);
                TestAssert.True(target.Health >= health, $"{champion} {loss}: the spell does not land");
                TestAssert.Near(0, hero.SpellCooldowns[slot], 0, $"{champion} {loss}: no cooldown");
                TestAssert.True(hero.Mana >= mana - 1e-6, $"{champion} {loss}: no cost");
            }
    }

    [Check("spells-150-target-seen-again-by-the-cast-frame-is-hit")]
    public static void TargetSeenAgainIsHit()
    {
        foreach (var loss in new[] { "untargetable", "stealth" })
        {
            using var match = LostTargetMatch("Garen", 3, out var hero, out var target, idleEnemy: false);
            var health = target.Health;
            LoseTarget(match, target, loss, seconds: 0.1);
            for (var i = 0; i < 24; i++) match.Runtime.Tick(LostTargetStep);
            TestAssert.True(target.Health < health - 50, loss + ": the R lands on a target that is back at the cast frame");
            TestAssert.Equal("", LostTargetStops(match, hero), loss + ": no stop");
        }
    }

    [Check("spells-150-missile-spell-target-dies-in-the-windup-sends-no-stop")]
    public static void MissileSpellTargetDeathSendsNoStop()
    {
        using var match = LostTargetMatch("Annie", 0, out var hero, out var target, idleEnemy: false);
        LoseTarget(match, target, "death");
        for (var i = 0; i < 15; i++) match.Runtime.Tick(LostTargetStep);
        TestAssert.Equal("", LostTargetStops(match, hero), "Riot's servers sent none for a missile spell");
    }

    private static Match LostTargetMatch(string champion, int slot, out Entity hero, out Entity target, bool idleEnemy, Position2? walkTo = null)
    {
        var match = new Match(champion, Team.Order, extraEnemy: true, autoAcquire: true);
        hero = match.Hero(0);
        target = match.Hero(1);
        hero.Position = new Position2(7000, 7000);
        target.Position = new Position2(7250, 7000);
        match.Hero(2).Position = idleEnemy ? new Position2(7000, 7120) : new Position2(12000, 12000);
        if (walkTo is { } goal) match.Move(0, goal);
        match.Runtime.Tick(LostTargetStep);
        match.Clear();
        match.Cast(0, slot, target);
        for (var i = 0; i < 3; i++) match.Runtime.Tick(LostTargetStep);
        return match;
    }

    private static void LoseTarget(Match match, Entity target, string loss, double seconds = 5)
    {
        switch (loss)
        {
            case "death": match.Runtime.Combat.Kill(target, match.Hero(0).NetId); break;
            case "stealth":
                match.Runtime.SpellBuffs.Add(target, "LostTargetProbe", BuffType.Invisibility, seconds, target.NetId, new BuffPayload { Stealthed = true });
                break;
            case "fog": target.Position = new Position2(11000, 11000); break;
            default:
                match.Runtime.SpellBuffs.Add(target, "LostTargetProbe", BuffType.Internal, seconds, target.NetId, new BuffPayload { Untargetable = true });
                if (loss == "untargetable-callback") match.Runtime.Spells.DestroyTargetedProjectiles(target.NetId);
                break;
        }
    }

    private static string LostTargetStops(Match match, Entity hero) => string.Join(",", match.Captures[0].Packets
        .Where(packet => Opcode(packet) == 0x39 && BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[1..]) == hero.NetId)
        .Select(packet => packet.Plaintext.Span[5]).Where(flags => flags is 0x05 or 0x14).Select(flags => flags.ToString("X2")));
}
