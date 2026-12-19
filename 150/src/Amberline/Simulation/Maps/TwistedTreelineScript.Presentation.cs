using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;

namespace Amberline.Simulation.Maps;

/// <summary>
/// NOT RETAIL. What the clients are shown of the Shadow Altars: their meter, chains, capture beams, lanterns, ghosts, minimap icons and team.
/// The 1.0.0.150 client ships every asset and no rule (the TreelineLantern* scripts are preloads only), so this follows RiotZed's Sundial
/// server (MIT, src/core/game_treeline.cpp and brain/claims/map.tt.*), whose capture traffic is read from recordings of Riot's 3.10 and 3.15
/// servers, with the names checked in the 1.0.0.150 client files:
/// <list type="bullet">
/// <item>The meter is the altar's mana (TT_Buffplat_L/R BaseMP 60000). Its idle particle rune_light_shards_left/right.troy reads flex 0:
/// two thirds is the dark third of its texture, 1 the blue third, one third the red one (Sundial map.tt.altar-meter). The flex is bound to the
/// unit's own resource by 0xDB mode 1 (<see cref="DominionPackets.CapturePointEvent"/>); without it the flex reads 0 and the shards are fully
/// blue, which is the full meter seen in game on 19 December 2026.</item>
/// <item>Locked from the start: tt_lock_neutral_l/r.troy, the buff TreelineLanternLock, the idle played as LockLoop1, minimap icon
/// AltarInitial. At the unlock: tt_unlock_neutral_l/r.troy, icon AltarUnlocked; 0.25 s later UnlockSequence and
/// tt_audio-altar_west/east_unlocked.troy.</item>
/// <item>While a team captures: tt_capturebeam_blue/purple.troy on each capturing champion, tt_capture_sound_left/right.troy on the altar
/// and treelinebuff1-9.troy, one per ninth of the capture (the preloads of TreelineLanternCap and TreelineLantern1-9).</item>
/// <item>At a capture: UnitChangeTeam, icon AltarLocked, tt_ghost(left|right)(blue|purple).troy and a voice line
/// (tt_vo_l/r_&lt;champion&gt;.troy for Elise, Evelynn, Hecarim, Karthus, Mordekaiser and Yorick, else generic1 for the match's first capture and
/// generic2 after); 3.1 s later tt_lock and tt_lockcomplete in the owner's colour. When the 90 s lock ends: tt_unlock in the owner's colour,
/// then UnlockSequence, the unlock sound and tt_altar_owned_blue/purple.troy.</item>
/// </list>
/// Reconstruction (Sundial marks the same points unknown): the meter's rest at two thirds and its direction per team, the lantern per ninth,
/// the 0.25 s and 3.1 s delays on a 1.0.0.150 server (they are 3.x timings), and which voice comes first. Not done: the altar's facing, the
/// orientation of the chains (Sundial's 4.17 values need effect flags the 1.0.0.150 wire is not known to have), TreelineLanternPostLock*,
/// tt_altar_chara_blue/purple.troy (a TreelineLanternLock preload no source places).
/// </summary>
public sealed partial class TwistedTreelineScript
{
    private const double LockEffectDelay = 3.1;
    private const double OpenDelay = 0.25;
    private const string LockBuff = "TreelineLanternLock";
    private static readonly string[] AltarVoices = ["Elise", "Evelynn", "Hecarim", "Karthus", "Mordekaiser", "Yorick"];

    /// <summary>The effects' wire; null (a match without clients' effects) shows nothing.</summary>
    public ISpellEffectSink? Effects { get; init; }

    /// <summary>The match's replication sync ids (the altar's mana block); null sends no mana.</summary>
    public Func<uint, uint>? SyncId { get; init; }

    private bool _capturedOnce;
    private readonly Dictionary<uint, HashSet<uint>> _told = [];

    private static string Colour(Team team) => team == Team.Order ? "blue" : team == Team.Chaos ? "purple" : "neutral";

    private string Side(AltarState altar) => ReferenceEquals(altar, Altars[0]) ? "l" : "r";

    private static string Icon(AltarState altar) => !altar.Unlocked ? "AltarInitial" : altar.Locked ? "AltarLocked" : "AltarUnlocked";

    /// <summary>An effect standing on the altar (unbound, the altar its target), replacing the one in <paramref name="slot"/>; null only ends it.</summary>
    private void AltarEffect(AltarState altar, ref uint slot, string? name, bool persistent = true)
    {
        if (Effects is not { } effects || altar.Unit is not { } unit) return;
        if (slot != 0)
        {
            effects.KillEffect(slot);
            slot = 0;
        }
        if (name is null) return;
        var id = effects.CreateEffect(name, altar.Position, target: altar.Position, targetNetId: unit.NetId, ownerPosition: altar.Position,
            persistent: persistent);
        if (persistent) slot = id;
    }

    private void PresentCreated(AltarState altar)
    {
        if (altar.Unit is not { } unit) return;
        // The meter at rest.
        unit.Mana = unit.MaxMana * 2.0 / 3.0;
        altar.SentMana = unit.Mana;
        AltarEffect(altar, ref altar.LockFx, $"tt_lock_neutral_{Side(altar)}.troy");
        _unitScripts.AddShippedBuff(unit, LockBuff, BuffType.Aura, AltarUnlockSeconds);
        SetLockedAnimation(altar, true);
    }

    private void SetLockedAnimation(AltarState altar, bool locked)
    {
        if (altar.Unit is not { } unit) return;
        unit.ScriptAnimationOverrides.Clear();
        if (locked) unit.ScriptAnimationOverrides["Idle1"] = "LockLoop1";
        Effects?.SetAnimationStates(unit, unit.ScriptAnimationOverrides.Select(pair => (pair.Key, pair.Value)).ToArray());
    }

    private void SendIcon(AltarState altar)
    {
        if (altar.Unit is { } unit) Send?.Invoke(SpawnPackets.UnitSetMinimapIcon(unit.NetId, Icon(altar)));
    }

    /// <summary>The opening unlock, the delayed chains of a capture, the end of a lock and the altar's opening after either unlock.</summary>
    private void PresentTimers(AltarState altar, double now)
    {
        if (altar.Unit is not { } unit) return;
        if (!altar.Unlocked && now >= AltarUnlockSeconds)
        {
            altar.Unlocked = true;
            AltarEffect(altar, ref altar.LockFx, null);
            AltarEffect(altar, ref altar.UnlockFx, $"tt_unlock_neutral_{Side(altar)}.troy");
            _unitScripts.Buffs?.Remove(unit, LockBuff, null);
            altar.OpenDue = now + OpenDelay;
            SendIcon(altar);
        }
        if (altar.LockEffectDue > 0.0 && now >= altar.LockEffectDue)
        {
            altar.LockEffectDue = 0.0;
            var lockName = $"{Colour(altar.Owner)}_{Side(altar)}.troy";
            AltarEffect(altar, ref altar.LockFlashFx, "tt_lockcomplete_" + lockName);
            AltarEffect(altar, ref altar.LockFx, "tt_lock_" + lockName);
        }
        if (altar.Locked && now >= altar.LockedUntil)
        {
            altar.Locked = false;
            altar.LockEffectDue = 0.0;
            AltarEffect(altar, ref altar.LockFlashFx, null);
            AltarEffect(altar, ref altar.LockFx, null);
            AltarEffect(altar, ref altar.UnlockFx, $"tt_unlock_{Colour(altar.Owner)}_{Side(altar)}.troy");
            _unitScripts.Buffs?.Remove(unit, LockBuff, null);
            altar.OpenDue = now + OpenDelay;
            SendIcon(altar);
        }
        if (altar.OpenDue > 0.0 && now >= altar.OpenDue)
        {
            altar.OpenDue = 0.0;
            SetLockedAnimation(altar, false);
            Effects?.PlayAnimation(unit, "UnlockSequence", lockAnimation: true, blend: false);
            AltarEffect(altar, ref altar.UnlockSoundFx, ReferenceEquals(altar, Altars[0]) ? "tt_audio-altar_west_unlocked.troy" : "tt_audio-altar_east_unlocked.troy");
            if (altar.Owner != Team.Neutral) AltarEffect(altar, ref altar.OwnedFx, $"tt_altar_owned_{Colour(altar.Owner)}.troy");
        }
    }

    /// <summary>The capture in progress: the beams of <paramref name="capturers"/>, the capture sound, the lantern and the meter.</summary>
    private void PresentCapture(AltarState altar, IReadOnlyList<Entity> capturers)
    {
        if (altar.Unit is not { } unit) return;
        if (Effects is { } effects)
        {
            foreach (var (hero, beam) in altar.Beams.ToArray())
            {
                if (capturers.Any(capturer => capturer.NetId == hero)) continue;
                effects.KillEffect(beam);
                altar.Beams.Remove(hero);
            }
            foreach (var hero in capturers)
            {
                if (altar.Beams.ContainsKey(hero.NetId)) continue;
                altar.Beams[hero.NetId] = effects.CreateEffect($"tt_capturebeam_{Colour(hero.Team)}.troy", hero.Position, target: hero.Position,
                    targetNetId: hero.NetId, bindNetId: hero.NetId, ownerPosition: hero.Position, persistent: true);
            }
            var sounding = capturers.Count > 0;
            if (sounding != (altar.CaptureSoundFx != 0))
                AltarEffect(altar, ref altar.CaptureSoundFx, sounding ? $"tt_capture_sound_{(ReferenceEquals(altar, Altars[0]) ? "left" : "right")}.troy" : null);
            var lit = altar.Capturing == Team.Neutral ? 0 : Math.Clamp((int)(altar.Progress * 9.0), 0, 9);
            if (lit != altar.Lantern)
            {
                altar.Lantern = lit;
                AltarEffect(altar, ref altar.LanternFx, lit == 0 ? null : $"treelinebuff{lit}.troy");
            }
        }
        var toward = altar.Capturing == Team.Order ? 1.0 : altar.Capturing == Team.Chaos ? -1.0 : 0.0;
        var mana = unit.MaxMana * (2.0 + toward * Math.Clamp(altar.Progress, 0.0, 1.0)) / 3.0;
        unit.Mana = mana;
        // Every server step the meter moves (30 a second), and nothing while it holds (contested, locked, at rest). The 1.0.0.150 client draws
        // the flex from the unit's mana as it last arrived, with no smoothing of its own (the mode 1 flex value, vtable 0xaf7854, GetValue
        // 0x98ced0, calls the unit's resource-share getter at every draw; Sundial map.tt.altar-meter, PARFlexValue::GetValue, the same in
        // 4.17), so the meter is as smooth as its updates. Sent only past a sixtieth of the third (6 a second over an 8 s capture), it moved
        // in visible jumps (owner, 0.1.15, 19 December 2026).
        if (mana == altar.SentMana) return;
        altar.SentMana = mana;
        if (Send is { } send && SyncId is { } syncId) send(CombatPackets.ReplicationPar(unit.NetId, (float)mana, (float)unit.MaxMana, syncId(unit.NetId)));
    }

    private void PresentCaptured(AltarState altar, Team before, Entity? capturer, double now)
    {
        if (altar.Unit is not { } unit) return;
        PresentCapture(altar, []);
        AltarEffect(altar, ref altar.UnlockFx, null);
        AltarEffect(altar, ref altar.UnlockSoundFx, null);
        AltarEffect(altar, ref altar.OwnedFx, null);
        altar.Locked = true;
        altar.OpenDue = 0.0;
        altar.LockEffectDue = now + LockEffectDelay;
        unit.Team = altar.Owner;
        Send?.Invoke(SpawnPackets.UnitChangeTeam(unit.NetId, altar.Owner));
        SendIcon(altar);
        _unitScripts.AddShippedBuff(unit, LockBuff, BuffType.Aura, AltarLockSeconds);
        SetLockedAnimation(altar, true);
        var west = ReferenceEquals(altar, Altars[0]);
        uint once = 0;
        AltarEffect(altar, ref once, $"tt_ghost{(west ? "left" : "right")}{Colour(altar.Owner)}.troy", persistent: false);
        var voice = capturer is not null && AltarVoices.Contains(capturer.ChampionName, StringComparer.OrdinalIgnoreCase)
            ? capturer.ChampionName.ToLowerInvariant() : _capturedOnce ? "generic2" : "generic1";
        AltarEffect(altar, ref once, $"tt_vo_{Side(altar)}_{voice}.troy", persistent: false);
        _capturedOnce = true;
    }

    /// <summary>
    /// What a client is owed when it first holds an altar (its creation carries none of it): the meter's binding to the altar's mana, its
    /// minimap icon and, once held, its team. Sent again to a client that lost the unit and holds it anew (a reconnect).
    /// </summary>
    public IReadOnlyList<PlaintextPacket> FirstSightState(uint heroNetId, IReadOnlySet<uint> known)
    {
        List<PlaintextPacket>? packets = null;
        if (!_told.TryGetValue(heroNetId, out var told)) _told[heroNetId] = told = [];
        for (var index = 0; index < Altars.Count; index++)
        {
            if (Altars[index].Unit is not { } unit) continue;
            if (!known.Contains(unit.NetId))
            {
                told.Remove(unit.NetId);
                continue;
            }
            if (!told.Add(unit.NetId)) continue;
            packets ??= [];
            packets.Add(DominionPackets.CapturePointEvent(unit.NetId, 0, (byte)index, parFlex: true));
            if (Altars[index].Owner != Team.Neutral) packets.Add(SpawnPackets.UnitChangeTeam(unit.NetId, Altars[index].Owner));
            packets.Add(SpawnPackets.UnitSetMinimapIcon(unit.NetId, Icon(Altars[index])));
        }
        return packets ?? (IReadOnlyList<PlaintextPacket>)[];
    }
}
