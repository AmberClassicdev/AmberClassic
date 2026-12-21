using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: what Lulu's written scripts (150/scripts; NOT RETAIL) send beside their numbers: the clip of Help, Pix!, the controller
/// spell of Pix's bolts and the effects the 150 stubs preload.
/// </summary>
public static class Authored150LuluPresentationChecks
{
    private static Match Arena(double foeAt)
    {
        var match = new Match("Lulu", foeChampion: "Orianna");
        match.Learn(5);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7000 + foeAt, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static List<string> Effects(Match match) => match.Log.EffectCalls.Select(e => e.Name.ToLowerInvariant()).ToList();

    private static void Shown(Match match, params string[] names)
    {
        var effects = Effects(match);
        foreach (var name in names) TestAssert.True(effects.Contains(name), $"{name} is shown ({string.Join(", ", effects)})");
    }

    [Check("scripting.authored150-lulu-pix-bolts-follow-the-controller-spell-and-show-their-hit")]
    public static void Bolts()
    {
        using var match = Arena(400);
        match.Hero.HeroAutoAcquire = true;
        match.Advance(1.2);
        var slots = match.Log.Casts.Select(c => (int)c.Slot).Where(s => s >= 42).ToList();
        TestAssert.True(slots.Count >= 4 && slots[0] == 45 && slots.Skip(1).Take(3).All(s => s == 42),
            $"LuluPassiveMissileController (ExtraSpell4), then three LuluPassiveMissile ({string.Join(",", slots)})");
        var hit = match.Log.EffectCalls.FirstOrDefault(e => e.Name.Equals("lulubasicattack_tar.troy", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(hit is not null && hit.Bind == match.Foe.NetId && hit.Bone == "C_BUFFBONE_GLB_CHEST_LOC", "the bolt's hit effect on the target's chest");
        TestAssert.True(Buff(match.Foe, "LuluFaerieMultishot") is not null || match.Log.Buffs.Any(b => b.Contains("LuluFaerieMultishot")),
            "the volley is the 150 client's LuluFaerieMultishot buff");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-lulu-spells-show-the-150-client-effects")]
    public static void SpellEffects()
    {
        using var match = Arena(400);
        TestAssert.True(match.Cast(0, null, at: match.Foe.Position), "Glitterlance casts");
        match.Advance(1.0);
        Shown(match, "lulu_q_mis_tar_01.troy");
        match.Refill();
        TestAssert.True(match.Cast(1, match.Foe), "Whimsy casts on the enemy");
        match.Advance(1.0);
        Shown(match, "lulu_w_cast_enemy-audio.troy", "lulu_w_polymorph_01.troy");
        var poof = match.Log.EffectCalls.First(e => e.Name.Equals("lulu_w_polymorph_01.troy", StringComparison.OrdinalIgnoreCase));
        match.Advance(3.0);
        TestAssert.False(match.Log.Killed.Contains(poof.Id), "the polymorph's effect plays to its end (Riot's server removed none of 99)");
        match.Refill();
        TestAssert.True(match.Cast(3, match.Hero), "Wild Growth casts");
        match.Advance(1.0);
        Shown(match, "lulu_r_cas.troy", "lulu_r_forward.troy");
        match.Advance(8.0);
        Shown(match, "lulu_r_expire.troy");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-lulu-help-pix-plays-its-clip-and-pix-blinks-there-and-back")]
    public static void HelpPix()
    {
        using var match = Arena(400);
        TestAssert.True(match.Cast(2, match.Foe), "Help, Pix! casts on the enemy");
        match.Advance(0.2);
        TestAssert.True(match.Log.Animations.Any(a => a.Contains("Lulu_spell3")), $"the Lulu_spell3 clip ({string.Join(" | ", match.Log.Animations)})");
        Shown(match, "lulu_e_tar.troy");
        TestAssert.True(match.Foe.Buffs.Any(b => b.Name == "LuluEVision") && match.Foe.Buffs.Any(b => b.Name == "LuluFaerieBurn"),
            "the enemy carries LuluFaerieBurn and LuluEVision, the buff that draws the watching eye");
        TestAssert.Equal(2, Effects(match).Count(e => e == "lulu_faerie_blink.troy"), "a blink where Pix was and one where it lands");
        match.Advance(8.0);
        TestAssert.Equal(4, Effects(match).Count(e => e == "lulu_faerie_blink.troy"), "two more when Pix comes back to Lulu");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
    [Check("scripting.authored150-lulu-pix-stops-its-attack-clip-when-it-moves-off-within-a-second")]
    public static void PixStopsItsClip()
    {
        // Riot's 1.0.0.150/151 replays: within 1 s of Pix's Attack1 each new path of Pix follows a StopAnimation 0x28 "03 00"; none later.
        using var match = Arena(1500);
        TestAssert.True(match.Cast(0, null, at: new Position2(7000, 7600)), "Glitterlance casts");
        match.Advance(0.05);
        var play = match.Log.Animations.LastOrDefault(a => a.Contains(" play ") && a.EndsWith(" Attack1", StringComparison.Ordinal));
        TestAssert.True(play is not null, $"Pix plays Attack1 ({string.Join(" | ", match.Log.Animations)})");
        var pix = play!.Split(' ')[2];
        var at = double.Parse(play.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
        match.Runtime.Spells.HeroOrders?.StartMove(match.Hero, new Position2(5600, 7000));
        match.Advance(3.0);
        var stops = match.Log.Animations.Where(a => a.Contains(" stop " + pix, StringComparison.Ordinal))
            .Select(a => double.Parse(a.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture) - at).ToList();
        TestAssert.True(stops.Count >= 1 && stops.All(d => d is > 0.0 and <= 1.05),
            $"Pix's clip is stopped as it moves off, only within 1 s of it ({string.Join(", ", stops)}; {string.Join(" | ", match.Log.Animations)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
    [Check("scripting.authored150-lulu-pix-is-riots-robotbuddy-pet-run-by-lulufairyai")]
    public static void PixIsRiotsPet()
    {
        // Riot's 1.0.0.150/151 replays: SpawnPet 0x36 "RobotBuddy", skin LuluFaerie, rank 1, 25000 s, buff LuluBuddyPassive, AI LuluFairyAI.lua.
        var aiFailures = new List<string>();
        using var match = Arena(1500);
        match.Runtime.Tibbers.Host.OnError = failure => aiFailures.Add($"{failure.Script}.{failure.Hook}: {failure.Message}");
        var pix = match.Runtime.World.Entities.Values.Single(unit => unit.OwnerNetId == match.Hero.NetId && unit.Name == "LuluFaerie");
        TestAssert.True(pix.PetState is { Kind: Amberline.Simulation.Pets.CloneKind.SpawnedPet } state && state.SpawnName == "RobotBuddy" &&
            state.SpawnBuffName == "LuluBuddyPassive" && state.SpawnAiScript == "LuluFairyAI.lua" && state.SpawnDuration == 25000.0 && state.Rank == 1,
            "a BBSpawnPet pet as Riot's");
        TestAssert.Equal("LuluFairyAI", Amberline.Simulation.Pets.SpawnedUnitAi.HostScript(pix.AiScript), "the spawned-unit host runs LuluFairyAI.luaobj");
        TestAssert.Equal(match.Hero.Team, pix.Team, "Lulu's team");
        match.Runtime.Spells.HeroOrders?.StartMove(match.Hero, new Position2(5600, 7000));
        match.Advance(3.0);
        TestAssert.True(Math.Abs(pix.Position.X - match.Hero.Position.X) < 250.0, $"Pix follows Lulu ({pix.Position.X:0} / {match.Hero.Position.X:0})");
        TestAssert.Equal(0, aiFailures.Count, "no AI script failure: " + string.Join("; ", aiFailures));
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
    [Check("scripting.authored150-lulu-pix-gets-an-npcdie-each-update-while-lulu-is-dead")]
    public static void PixNpcDieWhileLuluDead()
    {
        // Riot's 1.0.0.150/151 replays: while Lulu is dead Pix gets an NpcDie (0x9B, 132 0xA7) on each update, killer 0, @10 1, and lives on.
        // LuluFairyAI's OnOrder: owner = GetOwner(); if owner == nil then Die(me, DAMAGESOURCE_INTERNALRAW); return false end.
        var aiFailures = new List<string>();
        using var match = Arena(1500);
        match.Runtime.Tibbers.Host.OnError = failure => aiFailures.Add($"{failure.Script}.{failure.Hook}: {failure.Message}");
        var pix = match.Runtime.World.Entities.Values.Single(unit => unit.OwnerNetId == match.Hero.NetId && unit.Name == "LuluFaerie");
        var wire = Observe(match, match.Hero.Team, match.Hero);
        match.Advance(1.0);
        int Dies() => ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)wire.Packets)
            .Count(entry => entry.Packet.Plaintext.Span[0] == 0xA7 &&
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(entry.Packet.Plaintext.Span[1..]) == pix.NetId);
        TestAssert.Equal(0, Dies(), "no NpcDie on Pix while Lulu lives");
        match.Runtime.Combat.Kill(match.Hero, match.Foe.NetId);
        match.Advance(2.0);
        var dies = ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)wire.Packets)
            .Where(entry => entry.Packet.Plaintext.Span[0] == 0xA7 &&
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(entry.Packet.Plaintext.Span[1..]) == pix.NetId)
            .Select(entry => entry.Packet.Plaintext.ToArray()).ToList();
        TestAssert.True(dies.Count >= 6, $"an NpcDie on Pix on each update of the 2 s ({dies.Count})");
        TestAssert.True(dies.All(d => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(5)) == 0 && d[9] == 0 && d[10] == 1),
            "killer 0, damage source 1 (" + string.Join(" ", dies.Select(Convert.ToHexString)) + ")");
        TestAssert.True(pix.Alive, "Pix lives on");
        TestAssert.Equal(0, aiFailures.Count, "no AI script failure: " + string.Join("; ", aiFailures));
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}
