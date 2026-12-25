using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: an order given inside a spell's uncancellable windup goes out on the first step past the cast frame, counted from the step that
/// sent the cast packet (SpellWindup.SettleSeconds, SpellSystem.EndStep). Riot's 150 server: first route or attack +10 ms at the earliest.
/// </summary>
public static class HeldOrderChecks150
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
                    Order(match, 2, hero.Position + new Position2(0, -900));
                    match.Advance(4 * Step);
                    TestAssert.True(match.Cast(slot, match.Foe, at: match.Foe.Position), $"{champion}: the cast is accepted");
                    match.Advance(inStep * Step);
                    var clicked = match.Now;
                    if (second == "move") Order(match, 2, hero.Position + new Position2(0, 500));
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

    /// <summary>
    /// A click never turns the caster before the server's own cast frame, in the last steps of a windup or right after it. Xerath's Arcanopulse reads his
    /// facing there (its beam and its damage rectangle leave along it), Twisted Fate's Wild Cards throws its cards along it: a click accepted in
    /// the last step, the one a cast packet sent a step late adds, sent both the way the hero walked and the foe took nothing. Riot's 1.0.0.151
    /// replay 462aa71d: no walk before the beam in 28 Arcanopulses followed by one.
    /// </summary>
    [Check("orders.150-a-click-in-a-windup-never-turns-the-caster-before-the-cast-frame")]
    public static void AClickInAWindupNeverTurnsTheCasterBeforeTheCastFrame()
    {
        var failures = new List<string>();
        foreach (var (champion, castTime, locus) in new[] { ("Xerath", 0.6, false), ("Xerath", 0.6, true), ("TwistedFate", 0.25, false) })
            foreach (var step in new[] { Step, 0.016 })
                for (var clickStep = (int)((castTime - 0.05) / step); clickStep * step < castTime + 0.07; clickStep++)
                {
                    using var match = new Match(champion, foeChampion: "Orianna");
                    var hero = match.Hero;
                    void Advance(double seconds)
                    {
                        for (var elapsed = 0.0; elapsed < seconds - 1e-9; elapsed += step) match.Runtime.Tick(step);
                    }
                    hero.Level = 9;
                    match.Learn(5);
                    match.Foe.MaxHealth = match.Foe.Health = 50000.0;
                    match.Runtime.HeroStats.Refresh(hero, push: false);
                    match.Refill();
                    if (locus)
                    {
                        TestAssert.True(match.Cast(1, hero), "Locus of Power casts");
                        Advance(1.0);
                    }
                    match.Foe.Position = new Position2(hero.Position.X + 400.0, hero.Position.Z);
                    var hits = HitsOn(match, "Foe").Count;
                    TestAssert.True(match.Cast(0, at: new Position2(hero.Position.X + 900.0, hero.Position.Z)), $"{champion}: Q casts");
                    Advance(clickStep * step);
                    Order(match, 2, hero.Position + new Position2(-900, 0));
                    Advance(1.5 - clickStep * step);
                    if (HitsOn(match, "Foe").Count != hits + 1)
                        failures.Add($"{champion}{(locus ? " in Locus" : "")}, step {step:0.000}: a click {clickStep * step:0.000} s after the press, {HitsOn(match, "Foe").Count - hits} hits");
                    if (!locus && hero.Position.X > 6999.0) failures.Add($"{champion}, step {step:0.000}: the click at {clickStep * step:0.000} s was lost");
                }
        TestAssert.True(failures.Count == 0, string.Join("; ", failures));
    }

    private static void Order(Match match, byte order, Position2 at, uint target = 0)
    {
        var packet = ClientGameplayPackets.MoveOrder(match.Hero.NetId, order, at, target);
        TestAssert.True(match.Runtime.Session.DispatchGameplay(1, 1, packet.Plaintext.Span, match.Runtime.Dependencies.Gameplay), $"order {order}");
    }
}
