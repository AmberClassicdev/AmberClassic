using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.132: an order given inside a spell's uncancellable windup goes out on the first step past the cast frame, counted from the step that
/// sent the cast packet (SpellWindup.SettleSeconds, SpellSystem.EndStep). 60 recorded 1.0.0.132 games: first routes from +0 to +20 ms on, most often at +40 ms.
/// </summary>
public static class HeldOrderChecks
{
    [Check("orders.held-order-leaves-on-the-first-step-past-the-cast-frame")]
    public static void AHeldOrderLeavesOnTheFirstStepPastTheCastFrame()
    {
        var failures = new List<string>();
        foreach (var (champion, slot, spell) in new[] { ("Nunu", 2, "IceBlast"), ("Annie", 0, "Disintegrate"), ("Brand", 1, "BrandFissure") })
            foreach (var inStep in new[] { 1, 3, 6 })
                foreach (var second in new[] { "move", "attack", "none" })
                {
                    using var match = new Match(champion, foeChampion: "Orianna");
                    var hero = match.Hero;
                    hero.Level = 9;
                    match.Learn(5);
                    match.Foe.MaxHealth = match.Foe.Health = 50000.0;
                    match.Foe.Position = new Position2(hero.Position.X + 400.0, hero.Position.Z);
                    match.Runtime.HeroStats.Refresh(hero, push: false);
                    var capture = Observe(match, Team.Order, hero);
                    match.Advance(0.5);
                    var view = match.Runtime.Session.Participants[0].View;
                    view.Known.Add(match.Foe.NetId);
                    view.Visible.Add(match.Foe.NetId);
                    var data = GameData.Default.Spell(spell, 5);
                    TestAssert.True(data.CastDelay > 0.1 && GameData.Default.SpellHasUncancellableWindup(spell), $"{spell} has an uncancellable windup");
                    // The walk the "none" row hands back.
                    Order(match, 2, hero.Position + new Position2(0, 700));
                    match.Advance(4 * Step);
                    TestAssert.True(match.Cast(slot, match.Foe, at: match.Foe.Position), $"{champion}: the cast is accepted");
                    match.Advance(inStep * Step);
                    var clicked = match.Now;
                    if (second == "move") Order(match, 2, hero.Position + new Position2(100, 700));
                    if (second == "attack") Order(match, 3, match.Foe.Position, match.Foe.NetId);
                    match.Advance(1.0);
                    double First(double after, Func<byte[], bool> wanted) => capture.Packets
                        .Where(entry => entry.At > after + 1e-9 && entry.Packet.Plaintext.Length >= 5)
                        .Select(entry => (entry.At, Bytes: entry.Packet.Plaintext.ToArray()))
                        .Where(entry => BinaryPrimitives.ReadUInt32LittleEndian(entry.Bytes.AsSpan(1)) == hero.NetId && wanted(entry.Bytes))
                        .Select(entry => entry.At).FirstOrDefault(double.NaN);
                    var cast = First(0.5, bytes => bytes[0] == SpellPackets.CastSpellAnswerOpcode);
                    var order = First(cast, bytes => bytes[0] is 0x0D or 0x1D ||
                        bytes[0] == VisionPackets.WaypointListOpcode && (bytes.Length - 9) / 8 >= 2);
                    var late = order - cast - data.CastDelay;
                    // An attack order in range swings on the step after the one that applies it.
                    var steps = second == "attack" ? 2 : 1;
                    if (!(late >= SpellWindup.SettleSeconds - 1e-6 && late <= SpellWindup.SettleSeconds + steps * Step + 1e-6))
                        failures.Add($"{champion} {second} clicked {clicked - cast:0.000} s after the cast packet: the order left {late * 1000:0} ms after the cast frame");
                }
        TestAssert.True(failures.Count == 0, string.Join("; ", failures));
    }

    private static void Order(Match match, byte order, Position2 at, uint target = 0)
    {
        var packet = ClientGameplayPackets.MoveOrder(match.Hero.NetId, order, at, target);
        TestAssert.True(match.Runtime.Session.DispatchGameplay(1, 1, packet.Plaintext.Span, match.Runtime.Dependencies.Gameplay), $"order {order}");
    }
}
