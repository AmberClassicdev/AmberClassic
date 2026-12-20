using Amberline.Core;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150: Nidalee's Pounce after the 1.0.0.141 change (patch notes V1.0.0.141, League of Legends wiki): "If Pounce's movement
/// extends past Nidalee's current movement order location, that order will be cancelled; she will no longer automatically walk backwards to
/// that point." The rule is in the 1.0.0.150 copy of BbScriptMoves (PounceReachedTheMove).
/// </summary>
public static class NidaleeChecks150
{
    private static double Between(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    /// <summary>Cougar Nidalee walks east to <paramref name="orderX"/>, pounces east and stops; answers where she landed and where she is 1.5 s later.</summary>
    private static (Position2 Landed, Position2 Later) PounceDuringAWalk(double orderX)
    {
        using var match = new Match("Nidalee");
        match.Learn(1);
        match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, 1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9000, 9000);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        TestAssert.True(match.Cast(3), "Aspect of the Cougar");
        match.Advance(0.5);
        match.Refill();
        match.Hero.Facing = new Position2(1.0, 0.0);
        match.Runtime.Spells.HeroOrders!.StartMove(match.Hero, new Position2(orderX, 7000));
        match.Advance(Step);
        TestAssert.True(match.Cast(1, at: new Position2(match.Hero.Position.X + 300.0, 7000)), "Pounce");
        match.Advance(Step);
        TestAssert.True(match.Hero.ForcedMove is not null, "the leap is under way");
        for (var step = 0; step < 60 && match.Hero.ForcedMove is not null; step++) match.Advance(Step);
        var landed = match.Hero.Position;
        match.Advance(1.5);
        return (landed, match.Hero.Position);
    }

    [Check("authored150.nidalee-pounce-past-the-move-point-drops-the-order")]
    public static void PouncePastTheMovePointDropsTheOrder()
    {
        var (landed, later) = PounceDuringAWalk(7200.0);
        TestAssert.True(landed.X > 7250.0, $"she landed past the move point at 7200: {landed.X:F0}");
        TestAssert.True(Between(landed, later) < 5.0, $"and does not walk back to it: {landed.X:F0} -> {later.X:F0}");
    }

    [Check("authored150.nidalee-pounce-short-of-the-move-point-keeps-the-order")]
    public static void PounceShortOfTheMovePointKeepsTheOrder()
    {
        var (landed, later) = PounceDuringAWalk(8200.0);
        TestAssert.True(landed.X < 8200.0, $"she landed short of the move point at 8200: {landed.X:F0}");
        TestAssert.True(later.X > landed.X + 200.0, $"and walks on toward it: {landed.X:F0} -> {later.X:F0}");
    }

    /// <summary>Riven walks east to <paramref name="orderX"/>, casts Broken Wings east; answers where she landed and where she is 1.5 s later.</summary>
    private static (Position2 Landed, Position2 Later) BrokenWingsDuringAWalk(double orderX)
    {
        using var match = new Match("Riven");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9000, 9000);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Refill();
        match.Hero.Facing = new Position2(1.0, 0.0);
        match.Runtime.Spells.HeroOrders!.StartMove(match.Hero, new Position2(orderX, 7000));
        match.Advance(Step);
        TestAssert.True(match.Cast(0, at: new Position2(match.Hero.Position.X + 300.0, 7000)), "Broken Wings");
        match.Advance(Step);
        for (var step = 0; step < 30 && match.Hero.ForcedMove is null; step++) match.Advance(Step);
        TestAssert.True(match.Hero.ForcedMove is not null, "the dash is under way");
        for (var step = 0; step < 60 && match.Hero.ForcedMove is not null; step++) match.Advance(Step);
        var landed = match.Hero.Position;
        match.Advance(1.5);
        return (landed, match.Hero.Position);
    }

    // The same 1.0.0.141 note for Riven's Broken Wings.
    [Check("authored150.riven-broken-wings-past-the-move-point-drops-the-order")]
    public static void BrokenWingsPastTheMovePointDropsTheOrder()
    {
        var (landed, later) = BrokenWingsDuringAWalk(7150.0);
        TestAssert.True(landed.X > 7200.0, $"she landed past the move point at 7150: {landed.X:F0}");
        TestAssert.True(Between(landed, later) < 5.0, $"and does not walk back to it: {landed.X:F0} -> {later.X:F0}");
    }

    [Check("authored150.riven-broken-wings-short-of-the-move-point-keeps-the-order")]
    public static void BrokenWingsShortOfTheMovePointKeepsTheOrder()
    {
        var (landed, later) = BrokenWingsDuringAWalk(8200.0);
        TestAssert.True(landed.X < 8200.0, $"she landed short of the move point at 8200: {landed.X:F0}");
        TestAssert.True(later.X > landed.X + 200.0, $"and walks on toward it: {landed.X:F0} -> {later.X:F0}");
    }
}
