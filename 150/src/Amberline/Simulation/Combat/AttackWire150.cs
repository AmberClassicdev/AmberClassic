using System.Runtime.CompilerServices;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Combat;

/// <summary>
/// Patch 150: what a unit's basic attacks look like on the wire, as Riot's 1.0.0.150 server sent them (replays 14aa14e8, 5f6e5c45 and
/// the spectator stream 97b41d48, decoded in /mnt/project-files/150/replays; the same rules hold in RiotZed's 4.17 notes
/// wire.combat.basic-attack, server.combat.minion-continued-attacks and wire.combat.attack-extra-time).
/// <list type="bullet">
/// <item>An attack <em>sequence</em> is the run of attacks a unit makes on one target without moving and without an
/// InstantStopAttack (0x39 here, 0x33 in 150) between them. A new target, a move or a stop starts the next sequence.</item>
/// <item>The first attack of a sequence goes out as BasicAttackPos (0x1D, with the attacker's position); the further ones of a hero or a
/// turret as BasicAttack (0x0D). In the spectator stream 97b41d48, 372 of 374 hero 0x0C continue a sequence; every 0x1A on the same target
/// follows a 0x33.</item>
/// <item>A unit the client runs as an obj_AI_Minion (lane minions, monsters, pets: everything but heroes and turrets) repeats its last
/// attack every attack period on its own (CombatPackets.StopAttack), so Riot sent nothing for its further attacks: in 97b41d48 every
/// lane minion attack packet is a 0x1A, and a minion that killed its target over several seconds sent only its first 0x1A and the 0x33.</item>
/// </list>
/// The form is chosen per client (ReplicationDelivery): a client that did not get a sequence's first packet (out of sight, or the unit
/// left its sight since) gets the 0x1D, so its client starts the swing and, for a minion, its repeat.
/// </summary>
public static class AttackWire150
{
    private sealed class State
    {
        public uint Target;
        public Position2 At;
        public uint Sequence;
        public bool Open;
        public double DueStamp = double.NaN;
        public double Lateness;
    }

    /// <summary>The sequence an attack packet belongs to, and whether its unit's client repeats the attack on its own.</summary>
    public sealed record Meta(uint Attacker, uint Sequence, bool Repeats);

    private static readonly ConditionalWeakTable<Entity, State> States = new();
    private static readonly ConditionalWeakTable<PlaintextPacket, Meta> Metas = new();
    private static uint _nextSequence;

    /// <summary>Everything but heroes and turrets runs on its client as an obj_AI_Minion, which repeats its last attack.</summary>
    public static bool Repeats(Entity unit) => unit.UnitType is not (UnitType.Hero or UnitType.Turret);

    /// <summary>
    /// The sequence of an attack <paramref name="attacker"/> starts now on <paramref name="target"/>: the open one when the target is the
    /// same and the unit has not moved (more than a unit) since its last attack packet, else a new one.
    /// </summary>
    public static uint Begin(Entity attacker, Entity target)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        var state = States.GetOrCreateValue(attacker);
        var dx = attacker.Position.X - state.At.X;
        var dz = attacker.Position.Z - state.At.Z;
        if (!state.Open || state.Target != target.NetId || dx * dx + dz * dz > 1.0)
        {
            state.Sequence = Interlocked.Increment(ref _nextSequence);
            state.Target = target.NetId;
            state.Open = true;
        }
        state.At = attacker.Position;
        return state.Sequence;
    }

    /// <summary>An InstantStopAttack, a cast sent in a swing's place or anything else that ends the client's attack: the next attack starts a sequence.</summary>
    public static void End(Entity unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (States.TryGetValue(unit, out var state)) state.Open = false;
    }

    public static PlaintextPacket Tag(PlaintextPacket packet, Entity attacker, uint sequence)
    {
        Metas.AddOrUpdate(packet, new Meta(attacker.NetId, sequence, Repeats(attacker)));
        return packet;
    }

    public static Meta? MetaOf(PlaintextPacket packet) => Metas.TryGetValue(packet, out var meta) ? meta : null;

    /// <summary>
    /// The attack timer of <paramref name="unit"/> ran out <paramref name="lateness"/> seconds before the combat step at
    /// <paramref name="stamp"/> (the step's time). An attack started in that same step starts when the timer ran out.
    /// </summary>
    public static void NoteTimerRanOut(Entity unit, double lateness, double stamp)
    {
        var state = States.GetOrCreateValue(unit);
        state.DueStamp = stamp;
        state.Lateness = Math.Max(0.0, lateness);
    }

    /// <summary>
    /// How long before now an attack started at <paramref name="stamp"/> began: the time since its timer ran out when that happened
    /// within this step, else 0 (a first attack, or one that waited for range, a cast or its target, starts now). Riot's extraTime byte
    /// (wire.combat.attack-extra-time): in 14aa14e8, a turret firing again on the same target 1.29-1.31 s after its last shot carries
    /// -0.01 or -0.02, the ones that waited carry 0.
    /// </summary>
    public static double TakeLateness(Entity unit, double stamp)
    {
        if (!States.TryGetValue(unit, out var state) || state.DueStamp != stamp) return 0.0;
        state.DueStamp = double.NaN;
        return state.Lateness;
    }
}
