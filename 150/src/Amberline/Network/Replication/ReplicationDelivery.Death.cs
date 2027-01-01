using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Spells.Champions;

namespace Amberline.Network.Replication;

public sealed partial class ReplicationDelivery
{
    // Reconstruction: an attack or cast start the dying unit queued earlier in the step of its death is not sent. Since batch 692 Flush sends
    // the death in its place in the step (it was sent ahead of the step, where such a start played on the corpse); the start is still retired,
    // so no swing or cast begins on the client in the burst that kills its unit (the stock client's death routine, the client, would only
    // finish it again).
    private void DropPreDeathStarts()
    {
        // Retire earlier hero gestures and NPC attack/cast starts of a unit that dies later in the step.
        var laterDeaths = new HashSet<uint>();
        var laterNpcDeaths = new HashSet<uint>();
        for (var index = _pending.Count - 1; index >= 0; index--)
        {
            if (_pending[index] is LifecycleReplicationMessage death)
            {
                // Builders have stable opcodes and no side effects. Respawn
                // also uses this queue; only actual deaths retire earlier starts.
                var bytes = death.BuildPacket(death.VictimNetId).Plaintext.Span;
                if (bytes.Length == 0) continue;
                if (bytes[0] == 0xA7)
                    laterNpcDeaths.Add(death.VictimNetId);
                else if ((bytes[0] is 0x62 or 0x1E) &&
                         World.Get(death.VictimNetId)?.UnitType == UnitType.Hero)
                    laterDeaths.Add(death.VictimNetId);
            }
            else if (_pending[index] is SpellCastReplicationMessage cast &&
                     laterNpcDeaths.Contains(cast.CasterNetId))
                _pending.RemoveAt(index);
            else if (_pending[index] is PacketReplicationMessage packet &&
                     (IsPreDeathGesture(packet.Packet, laterDeaths) ||
                      IsPreDeathNpcStart(packet.Packet, laterNpcDeaths)))
                _pending.RemoveAt(index);
        }
    }

    /// <summary>
    /// 1.0.0.150 (20 December 2026): a champion's death (0x62, 0x5B on the 150 wire) goes out after the removes (0x80, 0x79) of the buffs its death
    /// clears. Riot's 1.0.0.150/151 servers sent the clear first: over 2 012 champion deaths in the replays (150, 1501, 151), 8 434 removes of
    /// the dying champion came in the frame before its 0x5B and 205 after it, and the champion-kill event (0xA0) came before it in 2 010. Ours
    /// sent the 0x5B first (the death's own packet, then the kill credit and RemoveNonPersistantBuffs, CombatService.Kill), so every remove
    /// reached a client that had already run its death on the unit. Players reported a slow that stays after the death it was on (Olaf's
    /// Undertow, Nasus' Wither, 20 December): what the stock client does with a remove after the death is not read in the client
    /// (Reconstruction); the order is Riot's.
    /// </summary>
    private void MoveHeroDeathsBehindTheirBuffClears()
    {
        for (var index = 0; index < _pending.Count; index++)
        {
            if (_pending[index] is not LifecycleReplicationMessage death) continue;
            var bytes = death.BuildPacket(death.VictimNetId).Plaintext.Span;
            if (bytes.Length == 0 || bytes[0] != 0x62 || World.Get(death.VictimNetId)?.UnitType != UnitType.Hero) continue;
            var last = -1;
            for (var later = index + 1; later < _pending.Count; later++)
            {
                // Not past the unit's next life (its reincarnation, 0x4E): only the clear of this death.
                if (_pending[later] is LifecycleReplicationMessage other && other.VictimNetId == death.VictimNetId &&
                    other.BuildPacket(other.VictimNetId).Plaintext.Span is { Length: > 0 } next && next[0] == 0x4E) break;
                if (_pending[later] is PacketReplicationMessage packet && packet.Packet.Plaintext.Length >= 5 &&
                    packet.Packet.Plaintext.Span[0] == 0x80 &&
                    System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet.Packet.Plaintext.Span[1..]) == death.VictimNetId)
                    last = later;
            }
            if (last < 0) continue;
            _pending.RemoveAt(index);
            _pending.Insert(last, death);
            index--;
        }
    }

    private static bool IsPreDeathNpcStart(PlaintextPacket packet, IReadOnlySet<uint> laterDeaths)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length == 0 || bytes[0] is not (0x0D or SpellPackets.CastSpellAnswerOpcode))
            return false;
        // Hero is the protocol's caster/attacker role even for NPCs. Targets
        // and launched missile/impact messages must survive (playtest B4 #2).
        return packet.EntityReferences.Any(reference =>
            reference.Role == LeaguePacketEntityRole.Hero && laterDeaths.Contains(reference.NetId));
    }

    private bool IsPreDeathGesture(PlaintextPacket packet, IReadOnlySet<uint> laterDeaths)
    {
        var bytes = packet.Plaintext.Span;
        if (bytes.Length < 14 || bytes[0] != 0xB9 || bytes[^1] != 0 ||
            bytes[13..^1].SequenceEqual("Death"u8)) return false;
        return packet.EntityReferences.Any(reference =>
            reference.Role == LeaguePacketEntityRole.Hero &&
            laterDeaths.Contains(reference.NetId) &&
            World.Get(reference.NetId)?.UnitType == UnitType.Hero);
    }

    private void EmitDeathRecap(
        ReplicationObserver observer,
        uint victimNetId,
        DeathRecapSnapshot snapshot)
    {
        if (!observer.Ready || !observer.DeathRecapReady || observer.HeroNetId != victimNetId ||
            snapshot.VictimNetId != victimNetId ||
            observer.View.DeathRecapGenerations.GetValueOrDefault(victimNetId) >= snapshot.Generation)
            return;
        var victim = World.Get(victimNetId);
        var killer = World.Get(snapshot.KillerNetId);
        // The native handler resolves the killer before entering recap. A
        // zero killer makes the client skip the builder; substituting another
        // actor would falsely attribute the death, so it is rejected too.
        if (victim is null || victim.Alive || !observer.View.Known.Contains(victimNetId) ||
            killer is null || !observer.View.Known.Contains(killer.NetId))
            return;
        var records = snapshot.Records
            .Where(record => record.VictimNetId == victimNetId &&
                record.AttackerNetId != 0 && record.Origin.IsSafe)
            .Select(record =>
            {
                // Patch 150: Riot names the unit that struck even when it is gone (160 of the 1 200 minion rows of its replays).
                if (record.Origin.Resolved) return record;
                var parent = record.Origin.ParentCasterNetId;
                var attackerUnavailable = World.Get(record.AttackerNetId) is null ||
                    !observer.View.Known.Contains(record.AttackerNetId);
                var canProject = record.ProjectToParentWhenAttackerUnavailable &&
                    record.Origin.EventSource == DeathRecapEventSource.Spell &&
                    parent != 0 && record.AttackerNetId != parent && attackerUnavailable &&
                    World.Get(parent) is not null && observer.View.Known.Contains(parent);
                return canProject ? record with { AttackerNetId = parent } : record;
            })
            .Where(record => record.Origin.Resolved || World.Get(record.AttackerNetId) is not null &&
                observer.View.Known.Contains(record.AttackerNetId) &&
                (record.Origin.ParentCasterNetId == 0 ||
                 (World.Get(record.Origin.ParentCasterNetId) is not null &&
                  observer.View.Known.Contains(record.Origin.ParentCasterNetId))))
            .ToArray();
        if (records.Length == 0) return;
        Send(observer, CombatPackets.DeathRecap(snapshot, records));
        observer.View.DeathRecapGenerations[victimNetId] = snapshot.Generation;
    }

    /// <summary>
    /// Whether an effect bound to a dead unit goes out unbound. Never on 1.0.0.150: Riot's server kept such an effect bound to its unit
    /// (Caitlyn's caitlyn_yordleTrap_trigger_sound to the sprung trap, 235 of 235; no unbound variant of a bound effect in 450 000 creates of
    /// the 1.0.0.150/151 replays). The 132 line unbound those of script- and pet-owned units (batch 419).
    /// </summary>
    internal static bool SendsUnboundWhenDead(Entity unit) => false;
}
