using Amberline.Simulation.Spells;

namespace Amberline.Network.Sessions;

/// <summary>
/// NOT RETAIL (1.0.0.150, 21 December 2026, after a player's report that every instant spell has a small delay): what an instant spell, a
/// summoner spell or an item use queued leaves for every client when the press is handled, instead of with the next simulation step.
/// <para>
/// Measured from the arrival of the press to the cast answer (0xB2), ping left out. Riot: 25 ms on average, 95 % under 45 ms (1 107 casts of the
/// recording player in four 1.0.0.150 player replays; the arrival is read off the server's ENet acknowledgement of the press). This server on a loopback
/// client: 22 ms with steps of 2 ms, 29 ms with steps of 9 ms and 40 ms with steps of 21 ms, the two means seen on the VPS, since the answer waited for
/// the next step and for that step's own work.
/// </para>
/// <para>
/// The whole delivery is flushed, so no packet overtakes another. A spell with a windup keeps waiting for the step: its missile leaves on a step, and
/// an earlier answer would move the client's cast frame against it. At most <see cref="MaximumPerStep"/> such flushes between two steps; the rest go
/// with the step. AMBERLINE_INSTANT_CASTS=0 in the server's environment turns it off.
/// </para>
/// </summary>
public sealed partial class MatchRuntimeNetwork
{
    private const int MaximumPerStep = 4;

    public static bool InstantCastsEnabled { get; set; } = Environment.GetEnvironmentVariable("AMBERLINE_INSTANT_CASTS") != "0";

    /// <summary>Presses whose packets left at once (diagnostics, server.health).</summary>
    public static long InstantCastsSent { get; private set; }

    private int _instantCastsThisStep;

    /// <summary>After a press of the connection's player was handled: sends what it queued (from <paramref name="mark"/> on), unless its hero winds up a spell.</summary>
    private void SendInstantCast(long connectionId, int mark)
    {
        if (!InstantCastsEnabled || _instantCastsThisStep >= MaximumPerStep || !_runtime.Session.Started ||
            _runtime.Delivery.QueueMark <= mark || !_observers.TryGetValue(connectionId, out var caster) || !caster.Ready ||
            _runtime.World.Get(caster.HeroNetId) is not { } hero || SpellWindup.IsWindingUp(hero, settled: true)) return;
        _instantCastsThisStep++;
        InstantCastsSent++;
        _runtime.Delivery.Flush();
        SendBatches();
        _host.Flush();
    }
}
