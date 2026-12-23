using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

/// <summary>The sight a flying missile gives its caster's team (<c>MissilePerceptionBubbleRadius</c>, SpellSystem.MissileSight).</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static bool Seen(Match match, int seat, int target) =>
        match.Runtime.Session.CurrentTargetVisible!(match.Hero(seat), match.Hero(target));

    private static double Apart(Position2 first, Position2 second) =>
        Math.Sqrt((first.X - second.X) * (first.X - second.X) + (first.Z - second.Z) * (first.Z - second.Z));

    // Flies the named missile past the hero of the seat "past" and returns the nearest and farthest distances at which the caster's team saw him.
    private static (double Closest, double Farthest, bool Entered, bool SeenAfter) FlyPast(Match match, string missile, int past, int viewer)
    {
        match.Clear();
        var (closest, farthest) = (double.MaxValue, 0.0);
        for (var step = 0; step < 300; step++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            match.Runtime.Delivery.Flush();
            foreach (var shot in match.Runtime.Spells.SharedProjectiles.Select(item => item.Snapshot))
            {
                if (!shot.Launched || !string.Equals(shot.SpellName, missile, StringComparison.OrdinalIgnoreCase)) continue;
                var distance = Apart(shot.Position, match.Hero(past).Position);
                closest = Math.Min(closest, distance);
                TestAssert.False(match.Runtime.Spells.MissileSight(match.Hero(past).Team).Any(), "the missile gives its enemies no sight");
                if (Seen(match, viewer, past)) farthest = Math.Max(farthest, distance);
            }
        }
        var entered = match.Captures[viewer].Packets.Any(packet => packet.Plaintext.Span is [0xC3, ..] and { Length: > 5 } bytes &&
            BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]) == match.Hero(past).NetId);
        return (closest, farthest, entered, Seen(match, viewer, past));
    }

    /// <summary>
    /// A flying missile with a <c>MissilePerceptionBubbleRadius</c> lights 1500 units around itself for its caster's team: the enemy hero stands
    /// beside the middle of the hawk's flight, out of every other sight.
    /// </summary>
    [Check("spells-hawkshot-reveals-around-itself-while-it-flies")]
    public static void HawkshotRevealsInFlight()
    {
        using var match = new Match("Ashe", Team.Order, extraEnemy: true);
        // Up the river's mouth and the middle lane: open ground.
        match.Hero(0).Position = new Position2(4400, 4500);
        match.Hero(0).SpellRanks[2] = 5;
        match.Hero(1).Position = new Position2(7300, 7400);
        match.Hero(2).Position = new Position2(1200, 12500);
        match.Runtime.Tick(1.0 / 30.0);
        match.Runtime.Delivery.Flush();
        TestAssert.False(Seen(match, 0, 1), "the enemy is in the fog before the cast");
        match.CastGround(0, new Position2(9300, 9300), slot: 2);
        var (closest, farthest, entered, after) = FlyPast(match, "AsheSpiritOfTheHawk", past: 1, viewer: 0);
        TestAssert.True(closest < 300.0, $"the hawk passes the enemy (closest {closest:0})");
        TestAssert.True(farthest is > 1350.0 and <= 1500.0, $"it reveals him up to 1500 units around itself (farthest {farthest:0})");
        TestAssert.True(entered, "and he enters Ashe's client's sight");
        TestAssert.False(after, "he is in the fog again once the hawk has landed far from him");
        TestAssert.False(match.Runtime.World.TimedVisionBubbles.Any(bubble => bubble.Radius == 1500.0),
            "no bubble packet: the client's own missile lights its fog");
    }

    /// <summary>Ace in the Hole's bullet does the same, and only for its caster's team.</summary>
    [Check("spells-ace-in-the-hole-bullet-reveals-for-its-team-only")]
    public static void AceInTheHoleRevealsInFlight()
    {
        using var match = new Match("Caitlyn", Team.Order, extraEnemy: true);
        match.Hero(0).Position = new Position2(5700, 5800);
        match.Hero(1).Position = new Position2(6500, 6600);
        match.Hero(2).Position = new Position2(7300, 7400);
        match.Runtime.Tick(1.0 / 30.0);
        match.Runtime.Delivery.Flush();
        TestAssert.False(Seen(match, 0, 2), "the second enemy is in the fog before the shot");
        match.Cast(0, 3, match.Hero(1));
        // The target leaves while the channel runs, so the bullet flies past the second enemy and away from Caitlyn.
        for (var step = 0; step < 20; step++) match.Runtime.Tick(1.0 / 30.0);
        match.Hero(1).Position = new Position2(9400, 9300);
        var (closest, farthest, _, _) = FlyPast(match, "CaitlynAceintheHoleMissile", past: 2, viewer: 0);
        TestAssert.True(closest < 1300.0, $"the bullet passes the enemy (closest {closest:0})");
        TestAssert.True(farthest is > 0.0 and <= 1500.0, $"it reveals him (farthest {farthest:0})");
    }
}
