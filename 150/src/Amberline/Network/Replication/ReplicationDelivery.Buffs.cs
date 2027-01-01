using Amberline.Core.Buffs;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Champions;
using System.Buffers.Binary;

namespace Amberline.Network.Replication;

public sealed partial class ReplicationDelivery
{
    /// <summary>
    /// The character-data layers the persistent ledger holds for a unit (pushed and not popped), in change-id order: what every observer that sees the
    /// unit is given, and the only layers the repair pass of <see cref="Flush"/> keeps (it pops any other layer a view holds).
    /// </summary>
    internal IReadOnlyList<CharacterDataReplicationMessage> CharacterDataOf(uint actor) =>
        _characterData.Values.Where(model => model.Actor == actor).OrderBy(model => model.Change).ToArray();

    /// <summary>
    /// A 0xBF add for a slot this client already holds under the same buff is a change of a live instance. The stock
    /// client tells the three packets apart (its buff manager's packet handler): 0xBF re-adds the
    /// instance and replays its activation sound and voice; NpcBuffUpdateCount (0x1F) carries the
    /// count (@6), the duration (@7) and the running time (@11) into the instance's resize routine,
    /// which restarts the slot's timers (the start is now minus the running time, the end is now plus the duration), rebuilds the stack to that
    /// count and notifies the HUD; NpcBuffReplace (0x32) does the same timer work (it also writes the torch's start anchor)
    /// with the count the slot already has, and ends in the instance's torch restart, which deactivates every auto-effect particle the instance
    /// holds and re-creates the four slots. Both silent forms therefore refresh the HUD timer the owner sees; what
    /// separates them is the stack count and the torch. A renewal of a buff whose template hands the client a particle
    /// of its own (see <c>BuffPayload.ClientActivationFx</c>) goes out as the 0x1F: it is the only renewal form that
    /// resets that timer without re-lighting the particle. Batch 157 part 3: the aura items re-add their aura
    /// every script period with <c>BUFF_RENEW_EXISTING</c>, and a 0x32 per period made Mana Manipulator's
    /// ZettasManaManipulator_itm.troy disappear and reappear once a second.
    /// The client's handlers are what the two silent
    /// packets exist for, and the 0xBF/0x1F/0x32 choice here matches them (0x32 is read as an in-place renewal). Retail's server
    /// buff manager is not in the client binary. Reconstruction: whether the torch particle the restart creates dies with the span it is created with (the
    /// call passes the copy's end - start) or only when the instance drops it is not recoverable from the client binary;
    /// the 0x1F is the safe renewal under either reading because it never re-creates the particle.
    /// Reconstruction: retail's choice of packet where the buff is stacked or renewed is unrecovered; this server decides per observer at
    /// delivery, from the ledger of what that client holds, because the buff lifecycle always emits an add.
    /// </summary>
    private PlaintextPacket AsHeldBuffUpdate(ReplicationView view, PlaintextPacket packet)
    {
        // The running time the add carries (ProtocolSpellEffectSink.WireRunning, the time the buff's timer has run) goes out on a fresh add and on the
        // count update, where it keeps the HUD ring's total; a renewal carries 0. 1.0.0.150 (1 January 2027): Riot's server sent it on an add to a client
        // that first sees a unit whose buff already runs: in the seven 1.0.0.150 replays, 1 441 adds (0xB4) of 31 131 carry one, next to the unit's
        // entry into vision, and running plus duration is the script's own duration (4.76 + 175.24); the renewals (0x2F) carry 0, 12 932 of 12 932.
        // We sent 0 on the add, so the ring and the client's start of the buff began at the sighting.
        if (!IsHeldRenewal(view, packet, out var add, out var held)) return packet;
        // 1.0.0.150 (20 December 2026): a renewal of a stacked copy (count above 1, a stack held at its cap included) goes out as the 0x1F
        // (0x1C on the 150 wire) carrying the unchanged count, never as the 0x32 (0x2F): replays 150/1501/151, 0 renewals 0x2F of a copy
        // whose count was above 1, against 10 062 count packets with an unchanged count for GravesPassiveGrit, 1 908 VolibearWStats,
        // 1 099 JaxRelentlessAssaultAS, Warwick's passive and Poppy's W alike. A single-count renewal goes by the script's add type
        // (BuffPayload.RenewsByCount150), a common control a native puts back (NearSight 880, Slow, Silence, Fear) by the count packet.
        return held.Count != add.Count || add.Count > 1 || RenewsByCount(add, packet)
            ? SpellPackets.UpdateBuffCount(add.TargetNetId, add.Slot, add.Count, add.Duration,
                add.CasterNetId, add.RunningTime)
            : SpellPackets.RenewBuff(add.TargetNetId, add.Slot, add.Duration, add.CasterNetId, 0f);
    }

    /// <summary>
    /// 1.0.0.150 (20 December 2026): an add for a slot whose copy of the same buff this client still holds but whose time has run out goes out
    /// after a remove of that copy, as Riot's server sent it. The wire carries the script's exact duration (ProtocolSpellEffectSink.WireDuration),
    /// so a buff re-added on the period of its own duration lapses on the client just before the re-add; Riot then sent the remove (0x79) and
    /// the fresh add (0xB4) in the same frame, and the renewal (0x1C) only while the copy was alive: replays 150/151, 15 815 removes and
    /// 15 863 adds against 47 061 renewals for Sona's three auras, the same pattern for AegisoftheLegionAuraFriend and WillOfTheAncientsFriendly.
    /// The held expiry (BuffLifecycle.TickBuffs) let the re-add take the slot and swallow that remove.
    /// </summary>
    private PlaintextPacket? LapsedCopyRemove(ReplicationView view, PlaintextPacket packet)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length < 21 || bytes[0] != SpellPackets.BuffAddOpcode ||
            !view.Buffs.TryGetValue((BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]), out var held))
            return null;
        var hash = BinaryPrimitives.ReadUInt32LittleEndian(bytes[9..]);
        if (held.Hash != hash || SimulationTime() < held.EndsAt + OwnPassGrace(packet)) return null;
        return SpellPackets.RemoveBuff(BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5], hash);
    }

    /// <summary>
    /// The renewal test of <see cref="AsHeldBuffUpdate"/>, shared with the buff pair rule (<see cref="CoalescesBuffPair"/>): the add carries a
    /// live count and finite times, and the view holds a copy of the same name in its slot that has not run out. A copy that has already run out is
    /// not a live instance to renew: both silent handlers return at once when the slot's stack list is empty, so the add stays an add and re-presents
    /// the buff. The periodic re-adds must not land here (BuffPayload.WireDurationMargin keeps the copy alive across the interval).
    /// </summary>
    private bool IsHeldRenewal(ReplicationView view, PlaintextPacket packet, out BuffAdd add,
        out (uint Hash, byte Count, double EndsAt) held)
    {
        held = default;
        var bytes = packet.Plaintext.Span;
        return SpellPackets.TryReadBuffAdd(bytes, out add) &&
            add.Count != 0 && float.IsFinite(add.Duration) && add.Duration >= 0f &&
            float.IsFinite(add.RunningTime) &&
            view.Buffs.TryGetValue((add.TargetNetId, add.Slot), out held) &&
            held.Hash == add.BuffNameHash &&
            SimulationTime() < held.EndsAt + OwnPassGrace(packet);
    }

    // 1.0.0.150: how long past its sent end a copy is still the one the server renews. The server's own expiry comes on the holder's pass, up to
    // 0.27 s after that end, and its remove clears the copy, so a copy held here is one the server still has (BbBuffRuntime.MeetsLapsed).
    private static double OwnPassGrace(PlaintextPacket packet) => packet.MeetsLapsedBuff ? 0.3 : 0.0;

    /// <summary>
    /// Reconstruction (batch 389): pairs this flush's buff adds and removes of one name on one unit. Two buff packets pair when they are adjacent for their
    /// unit and slot (0xBF, 0x7F, 0x1F and 0x32 are the slot's packets, so any other one of them between keeps the pair apart), one is an add and the other
    /// a remove of the same name hash, and both carry the same observer target and global flag, so they reach a viewer alike. A retirement ends the run:
    /// it clears a unit's buffs from the ledger mid-flush. A renewal changes only the copy the client
    /// already holds.
    /// </summary>
    private void PairBuffDeltas()
    {
        _buffPartners.Clear();
        var open = new Dictionary<(uint Unit, byte Slot), PacketReplicationMessage>();
        foreach (var message in _pending)
        {
            if (message is TemporaryCasterRetirementMessage)
            {
                open.Clear();
                continue;
            }
            if (message is not PacketReplicationMessage packet) continue;
            var bytes = packet.Packet.Plaintext.Span;
            if (bytes.Length < 6 || bytes[0] is not (SpellPackets.BuffAddOpcode or 0x80 or
                    SpellPackets.BuffUpdateCountOpcode or SpellPackets.BuffReplaceOpcode))
                continue;
            var key = (BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]);
            if (open.Remove(key, out var prior) && IsBuffPairMate(prior, packet))
            {
                _buffPartners[prior] = (packet, true);
                _buffPartners[packet] = (prior, false);
            }
            else
                open[key] = packet;
        }
    }

    // An add and a remove of one name hash that share an observer target and a global flag.
    private static bool IsBuffPairMate(PacketReplicationMessage first, PacketReplicationMessage second)
    {
        if (first.ObserverId != second.ObserverId || first.Global != second.Global) return false;
        var a = first.Packet.Plaintext.Span;
        var b = second.Packet.Plaintext.Span;
        return IsBuffAddOrRemove(a) && IsBuffAddOrRemove(b) && (a[0] == 0x80) != (b[0] == 0x80) &&
            BuffNameHashOf(a) == BuffNameHashOf(b);
    }

    private static bool IsBuffAddOrRemove(ReadOnlySpan<byte> bytes) => bytes.Length > 0 && bytes[0] switch
    {
        SpellPackets.BuffAddOpcode => bytes.Length >= 13,
        0x80 => bytes.Length >= 10,
        _ => false,
    };

    // The name hash of a buff add (0xBF, at offset 9) or of a remove (0x7F, at offset 6); the caller has checked the length.
    private static uint BuffNameHashOf(ReadOnlySpan<byte> bytes)
    {
        var offset = bytes[0] == SpellPackets.BuffAddOpcode ? 9 : 6;
        return BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..]);
    }

    /// <summary>
    /// Reconstruction (batch 389): whether one half of a paired buff delta stays off this observer's wire. The decision reads what the observer holds: the
    /// ledger of delivered packets (<see cref="TrackBuff"/>). An add goes out even when its remove follows in the same flush (1.0.0.150, 21 December
    /// 2026): Riot's servers sent both, 20 504 such pairs under 260 buff names in the replays, and the add is what plays the buff's OnBuffActivate
    /// sound. It was left off until then, so an Ignite whose first tick killed in the frame of its cast was silent. A remove of a slot the observer
    /// holds nothing in is a no-op, so it is left off. A remove of a copy the observer holds goes out, and so does the add that follows it (see the note in the body); the 132 line turns
    /// that pair into one renewal. The second half of a remove-then-add pair always goes out. Both halves are
    /// judged against the same ledger state for the slot: nothing between them touches it, and both are routed to the observer or neither is.
    /// </summary>
    private bool CoalescesBuffPair(PacketReplicationMessage message, (PacketReplicationMessage Partner, bool First) pair,
        IReadOnlySet<uint> routeVisible, ReplicationObserver observer)
    {
        if (!CanRoute(pair.Partner.Packet, observer.View, routeVisible, pair.Partner.Global)) return false;
        var bytes = message.Packet.Plaintext.Span;
        var holds = observer.View.Buffs.TryGetValue(
            (BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]), out var copy);
        if (bytes[0] == SpellPackets.BuffAddOpcode) return false;
        if (!pair.First) return !holds;
        // 1.0.0.150 (20 December 2026): a remove of a copy the observer holds goes out, and the add that follows it is a fresh add, as Riot's server
        // sent a buff that a script clears and adds back in one frame. Replays 150/151: Irelia's IreliaIonianDuelist (CharScriptIrelia: BBSpellBuffClear,
        // then BBSpellBuffAdd, every second) is 1 893 removes (0x79) each followed by its add (0xB4) in the same frame and no renewal (0x2F) at all;
        // with the copy still alive at the remove: TurretShield 191 pairs, AegisoftheLegionAuraFriend 15, Irelia and Taunt 2 each.
        return !holds;
    }

    /// <summary>
    /// Whether a single-count renewal of the buff in this add's slot goes out as the count packet: Riot's choice by the script's add type, else the
    /// silent form for a buff that paints an activation particle of its own on the client.
    /// </summary>
    private bool RenewsByCount(BuffAdd add, PlaintextPacket packet)
    {
        if (World.Get(add.TargetNetId)?.Buffs.FirstOrDefault(buff => buff.Slot == add.Slot) is not { } live)
            return packet.RenewsByCount150; // gone before this flush: its remove follows
        return live.Payload.RenewsByCount150 ?? (live.Payload.ClientActivationFx || live.Type is BuffType.NearSight or BuffType.Silence or BuffType.Fear or BuffType.Stun);
    }

    private static bool IsRefreshRebuilt(PlaintextPacket packet)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.IsEmpty)
            return false;

        return bytes[0] is
            0x3C or 0x81 or 0x67 or 0xC3 or 0xB6 or 0x55 or 0x3A or
            0xEF or 0xF0 or 0x7C or 0x26 or 0x38;
    }

    private void SendCharacterData(ReplicationObserver observer, CharacterDataReplicationMessage model)
    {
        if (model.All)
        {
            // BBPopAllCharacterData sends its 5-byte 0x6A whatever the stack holds; the client clears the unit's whole stack.
            observer.View.CharacterData.RemoveWhere(held => held.Actor == model.Actor);
            Send(observer, model.Packet);
            return;
        }
        var key = (model.Actor, model.Change);
        if (model.SkinName is not null)
        {
            if (observer.View.CharacterData.Add(key)) Send(observer, model.Packet);
            return;
        }
        // 1.0.0.150: the 9-byte pop (0x64, handler 0x814a60) erases only the first entry of the stack with this id (0x923c20); the other layers
        // of the unit stay on the client, so the view forgets only this one. (In 132 both pop handlers sat on 0x6B and a pop cleared the whole
        // stack; forgetting them all here made the repair pass of Flush push the remaining layers a second time, and the next pop of such a
        // layer left its duplicate on the client.)
        if (!observer.View.CharacterData.Remove(key)) return;
        Send(observer, model.Packet);
    }

    private static bool IsCharacterFadePush(PlaintextPacket packet,
        out (uint Actor, short FadeId) key)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length >= 7 && bytes[0] == 0xBB)
        {
            key = (BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]),
                BinaryPrimitives.ReadInt16LittleEndian(bytes[5..]));
            return true;
        }
        key = default;
        return false;
    }

    private static bool IsCharacterFadePop(PlaintextPacket packet,
        out (uint Actor, short FadeId) key)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length >= 7 && bytes[0] == 0x34)
        {
            key = (BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]),
                BinaryPrimitives.ReadInt16LittleEndian(bytes[5..]));
            return true;
        }
        key = default;
        return false;
    }

    // Every delivered 0xBF/0x1F/0x32/0x7F passes here, so the ledger is exactly what
    // this client holds: live adds, stack updates, renewals, snapshot adds and fog-routed removals.
    // 0xBF: slot @5, count @7, name hash @9, duration float @17.
    // 0x1F: slot @5, count @6, duration float @7 (it keeps the held buff's name hash).
    // 0x32: slot @5, duration float @10 (it keeps the held buff's name hash and count).
    private void TrackBuff(ReplicationView view, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 21 && bytes[0] == SpellPackets.BuffAddOpcode)
            view.Buffs[(BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5])] =
                (BinaryPrimitives.ReadUInt32LittleEndian(bytes[9..]), bytes[7],
                    SimulationTime() + BinaryPrimitives.ReadSingleLittleEndian(bytes[17..]));
        else if (bytes.Length >= 11 && bytes[0] == SpellPackets.BuffUpdateCountOpcode)
        {
            var key = (BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]);
            if (view.Buffs.TryGetValue(key, out var held))
                view.Buffs[key] = (held.Hash, bytes[6],
                    SimulationTime() + BinaryPrimitives.ReadSingleLittleEndian(bytes[7..]));
        }
        else if (bytes.Length >= 18 && bytes[0] == 0x32)
        {
            var key = (BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]);
            if (view.Buffs.TryGetValue(key, out var held))
                view.Buffs[key] = (held.Hash, held.Count,
                    SimulationTime() + BinaryPrimitives.ReadSingleLittleEndian(bytes[10..]));
        }
        else if (bytes.Length >= 6 && bytes[0] == 0x80)
            view.Buffs.Remove((BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), bytes[5]));
    }
}
