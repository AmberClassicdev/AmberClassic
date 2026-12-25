using Amberline.Core;
using Amberline.Simulation.Buffs;

namespace Amberline.Simulation.Spells;

/// <summary>
/// The one notion of "the hero's client refuses a plain stop now", for every cast path (hand-written champions, the
/// BuildingBlocks engine, summoners, Recall, item actives): the server holds a hero order for exactly the window the client
/// refuses a stop in.
/// <para>
/// The client rule, the cancel-blocked check, which the plain Stop that every move, attack and cast
/// order ends in asks first (the caster's stop). Let B be "the cast frame has not run" (the
/// caster's cast-frame flag, is 0) and A be "the channel is open" (the channel flag is 0 after the cast frame). A spell with
/// <c>CantCancelWhileWindingUp</c> refuses while B, whatever the caster's status. A spell with
/// <c>CantCancelWhileChanneling</c> refuses while A, unless the caster is suppressed or cannot cast (ActionState bit 7 or
/// bit 1 clear, <see cref="CharacterState"/>) and the spell is not <c>CannotBeSuppressed</c>: the status ends that refusal,
/// and only that one.
/// </para>
/// <para>
/// The windows are read off the cast packet (0xBD) when it arrives. The windup runs from its arrival to the cast frame
/// (the spell-caster init: mTimeCast = arrival + ExtraCastTime + DesignerCastTime). The channel
/// opens at the cast frame: the cast-frame routine clears the channel flag there when the spell has a ChannelDuration
/// (the channel duration), the cast is not an auto attack (the cast info's isAutoAttack flag is 0; batch 246) and
/// the cast routine returned 1. That function returns 0 in two cases only: the gate
/// the gate holds, the CastType (the spell data's cast type) is 1, 2 or 3 and the cast info's missile id already resolves to
/// an object; or the cast info has no SData ("SData not found for caster"). Every CastType case ends in 1. It closes at mTimeSpellEnd
/// (arrival + ExtraCastTime + DesignerTotalTime, where the update step sets the channel flag again and stops
/// the caster). A channel whose stop is accepted ends early
/// (<see cref="End"/>). Reconstruction: what the retail server does with the refused order (the blocked flag is returned to a native
/// caller in no binary we hold) is unrecovered, so an order that arrives inside a window is held, the latest wins, and applied once
/// the stop is accepted (the cast completes, then the order), as Recall's has been since batch 47 (owner decision, 18 October 2026).
/// </para>
/// </summary>
internal static class SpellWindup
{
    /// <summary>
    /// How long after the server's window a held order waits before it is applied. 1.0.0.150 copy: 5 ms, so an order goes out on the first
    /// step that ends at least 5 ms after the window (132: 0.1 s, a margin of the 132 line for a client whose own windup would not be over yet).
    /// Evidence: Riot's 150 server applied the order on its next frame. In the two 1.0.0.150 spectator replays (97b41d48, ef6436cb) the first
    /// route of a hero after its cast frame comes about +10, +40 or +70 ms after it, on Riot's ~32 ms frames (1 264 casts; the earliest group is
    /// 122 routes from +5 to +20 ms, none from 0 to +5), and so does its first attack (498 casts, 17 from +5 to +20 ms). For a 0.25 s cast that is +10 ms at the earliest there and +17 ms here (+117 ms before).
    /// Reconstruction: the margin itself; it also keeps an order behind the step that runs the spell's own cast frame when their two countdowns
    /// round differently. The order and the cast packet travel the same way, so the client is past its own window by the same margin, less
    /// the jitter of the trip, as with Riot's server. AMBERLINE_CAST_SETTLE_MS (0 to 500) in the server's environment sets another margin.
    /// </summary>
    internal static readonly double SettleSeconds = ReadSettleSeconds();

    private static double ReadSettleSeconds() =>
        double.TryParse(Environment.GetEnvironmentVariable("AMBERLINE_CAST_SETTLE_MS"), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var milliseconds) && milliseconds is >= 0.0 and <= 500.0
            ? milliseconds / 1000.0
            : 0.005;

    // 1.0.0.150 copy: how the windows of a hero stand to the packet that opened them. A packet leaves at the end of a step (the delivery
    // flush) and the client's window starts at its receipt. A press read between two steps (the network pump, a robot's order) leaves with the
    // next step, whose Tick already counts: the client's window ends one step after this one's, and a held order waits that step too.
    // Stopped: that cast's frame has run early or its channel was stopped, so a new order is accepted at once; one already held keeps its wait.
    private enum Sending { Queued, StepLate, Stopped }
    private const double StepSeconds = 1.0 / 30.0;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object> Sent = new();

    private static double SettleOf(Entity hero) =>
        Sent.TryGetValue(hero, out var state) && state is Sending.StepLate or Sending.Stopped ? SettleSeconds + StepSeconds : SettleSeconds;

    /// <summary>
    /// The step a cast packet sent a step late adds to its windows. The server runs that cast's own cast frame the same step later
    /// (<see cref="SpellSystem.WindupLead"/>), so an order is refused until then: a click accepted in that last step turned the hero before the
    /// frame, and a spell whose script reads his facing there went the way he walked (Xerath's Arcanopulse, beam and damage). Riot's 1.0.0.151
    /// replay 462aa71d: 28 Arcanopulses followed by a walk, 0 walks before the beam (the earliest 5 ms after it). Riot's 1.0.0.150 and 151 replays:
    /// of 22 612 uncancellable windups followed by a route (Varus's Q and Shyvana's dragon E left out), 133 have it in the last 33 ms before the cast frame, 4 890 in the 33 ms after it.
    /// With AMBERLINE_CAST_LEAD=0 the cast frame counts from the press, so there is no such step.
    /// </summary>
    private static double LeadOf(Entity hero) =>
        SpellSystem.CountsWindupFromPacket && Sent.TryGetValue(hero, out var state) && state is Sending.StepLate ? StepSeconds : 0.0;

    /// <summary>The step that sends the queued cast packets is over (its deferred orders included): a cast made in it, after its Tick, is on time.</summary>
    internal static void StepSent(Entity hero)
    {
        if (Sent.TryGetValue(hero, out var state) && state is Sending.Queued) Sent.Remove(hero);
    }

    /// <summary>A cast packet that starts a windup of <paramref name="seconds"/> (the later end wins when windups overlap).</summary>
    internal static void Begin(Entity caster, double seconds)
    {
        caster.CastWindupRemaining = Math.Max(caster.CastWindupRemaining, seconds);
        Sent.AddOrUpdate(caster, Sending.Queued);
    }

    /// <summary>
    /// A cast packet whose spell is a channel: the channel opens <paramref name="opensIn"/> seconds from now (its cast frame) and
    /// closes <paramref name="endsIn"/> seconds from now (the packet's mTimeSpellEnd). A new cast replaces the previous channel window.
    /// </summary>
    internal static void BeginChannel(Entity caster, double opensIn, double endsIn, bool cannotBeSuppressed)
    {
        caster.CastChannelOpensIn = opensIn;
        caster.CastChannelEndsIn = endsIn;
        caster.CastChannelCannotBeSuppressed = cannotBeSuppressed;
        Sent.AddOrUpdate(caster, Sending.Queued);
    }

    /// <summary>
    /// The channel stopped (a stun, a lost target, a displacement, a stop the player's order was accepted for): its window ends now, so the
    /// stop the client refused is no longer refused and a held order is applied after the settle time. The windup is not touched.
    /// </summary>
    internal static void End(Entity caster)
    {
        if (caster.CastChannelEndsIn is not { } ends) return;
        caster.CastChannelEndsIn = Math.Min(ends, 0.0);
        if (!IsBeforeCastFrame(caster)) MarkStopped(caster);
    }

    /// <summary>A later cast ran the pending cast frame there and then (<c>BbChampionModule.FireWindupCastFrames</c>): the windup is over now.</summary>
    internal static void EndWindup(Entity caster)
    {
        caster.CastWindupRemaining = Math.Min(caster.CastWindupRemaining, 0.0);
        MarkStopped(caster);
    }

    private static void MarkStopped(Entity caster)
    {
        if (Sent.TryGetValue(caster, out var state) && state is Sending.StepLate) Sent.AddOrUpdate(caster, Sending.Stopped);
    }

    /// <summary>The unit died: both windows end and nothing may wait behind them, not even the settle time. A new life starts with no window.</summary>
    internal static void Retire(Entity unit)
    {
        unit.CastWindupRemaining = -SettleSeconds;
        unit.CastChannelEndsIn = null;
        Sent.Remove(unit);
    }

    /// <summary>Counts both windows down by one step; each runs on to the end of its settle time and stays there.</summary>
    internal static void Tick(Entity hero, double dt)
    {
        if (Sent.TryGetValue(hero, out var state) && state is Sending.Queued) Sent.AddOrUpdate(hero, Sending.StepLate);
        var settle = SettleOf(hero);
        if (hero.CastWindupRemaining > -settle)
            hero.CastWindupRemaining = Math.Max(-settle, hero.CastWindupRemaining - dt);
        if (hero.CastChannelEndsIn is { } ends && ends > -settle)
        {
            hero.CastChannelOpensIn -= dt;
            hero.CastChannelEndsIn = Math.Max(-settle, ends - dt);
        }
    }

    /// <summary>
    /// Whether the hero's client still refuses a stop, or the server's own cast frame is still to come (<see cref="LeadOf"/>). With
    /// <paramref name="settled"/> the hold of an order already waiting also covers the settle time after the server's window
    /// (<see cref="SettleSeconds"/>, and a step for a cast sent a step late).
    /// </summary>
    internal static bool IsWindingUp(Entity hero, bool settled = false)
    {
        var floor = settled ? -SettleOf(hero) : -LeadOf(hero);
        return hero.CastWindupRemaining > floor || ChannelRefuses(hero, floor);
    }

    /// <summary>
    /// The windup half of <see cref="IsWindingUp"/>: the cast frame of an uncancellable spell is still to come, whatever its channel does after.
    /// </summary>
    internal static bool IsBeforeCastFrame(Entity hero, bool settled = false) =>
        hero.CastWindupRemaining > (settled ? -SettleOf(hero) : -LeadOf(hero));

    /// <summary>
    /// The channel branch of <c>IsCancelBlocked</c>: refused while the channel is open, unless the caster is suppressed or cannot cast and
    /// the spell is not <c>CannotBeSuppressed</c> (the branch A of the listing: only the windup flag refuses then).
    /// </summary>
    private static bool ChannelRefuses(Entity hero, double floor)
    {
        if (hero.CastChannelEndsIn is not { } ends || hero.CastChannelOpensIn > 0.0 || ends <= floor) return false;
        if (hero.CastChannelCannotBeSuppressed) return true;
        var state = CharacterState.Of(hero);
        return state.CanCast && !state.Suppressed;
    }
}
