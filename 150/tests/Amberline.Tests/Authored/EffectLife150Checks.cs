using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. How long the effects of champions G to L stay, and how often they come back, as Riot's 1.0.0.150/151 replays show
/// (21 December 2026): an effect sent and killed at once is never seen, one never killed piles up.
/// </summary>
public static class EffectLife150Checks
{
    private static Match Arena(string hero, double foeAt = 200, int skin = 0)
    {
        var match = new Match(hero, foeChampion: "Orianna");
        match.Hero.SkinId = skin;
        match.Learn(6);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7000 + foeAt, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static List<uint> Ids(Match match, string name) =>
        match.Log.EffectCalls.Where(call => string.Equals(call.Name, name, StringComparison.OrdinalIgnoreCase)).Select(call => call.Id).ToList();

    private static void NoFailure(Match match) =>
        TestAssert.Equal(string.Empty, string.Join(" | ", match.Module.ScriptFailures.Select(failure => failure.Message)), "no script failure");

    [Check("authored150.jax-empowered-blow-shows-its-effect-once-and-leaves-it")]
    public static void JaxEmpower()
    {
        using var match = Arena("Jax", 125);
        TestAssert.True(match.Cast(1, match.Hero), "Empower casts");
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(2.0);
        var hits = Ids(match, "EmpowerTwoHit_tar.troy");
        TestAssert.Equal(1, hits.Count, "one effect for the blow");
        TestAssert.False(match.Log.Killed.Contains(hits[0]), "it plays to its end");
        NoFailure(match);
    }

    [Check("authored150.garen-perseverance-shows-its-heal-while-it-runs")]
    public static void GarenHeal()
    {
        using var match = Arena("Garen", 2000);
        match.Advance(1.5);
        var heals = Ids(match, "garen_heal.troy");
        TestAssert.Equal(1, heals.Count, "one heal effect");
        TestAssert.False(match.Log.Killed.Contains(heals[0]), "it stays while he regenerates");
        NoFailure(match);
    }

    [Check("authored150.gatekeeper-galio-throws-his-own-gust")]
    public static void GalioGust()
    {
        foreach (var skin in new[] { 0, 4 })
        {
            using var match = Arena("Galio", 600, skin);
            TestAssert.True(match.Cast(2, at: match.Foe.Position), "Righteous Gust casts");
            match.Advance(0.6);
            var gatekeeper = match.Module.Router!.Missiles.Live.Any(missile => missile.SpellName == "GalioRGMGatekeeper");
            TestAssert.Equal(skin == 4, gatekeeper, $"skin {skin}: its missile");
            match.Advance(1.4);
            TestAssert.True(Ids(match, skin == 4 ? "galio_gatekeeper_windTunnel_rune.troy" : "galio_windTunnel_rune.troy").Count > 3, $"skin {skin}: the wind runes lie on its way");
            TestAssert.True(HitsOn(match, "Foe").Count(hit => hit.Kind.StartsWith("Spell")) == 1, $"skin {skin}: one hit ({string.Join(", ", HitsOn(match, "Foe"))})");
            NoFailure(match);
        }
    }

    [Check("authored150.leona-swings-in-her-fourth-attack-slot-while-eclipse-is-up")]
    public static void LeonaEclipse()
    {
        using var match = Arena("Leona", 1500);
        TestAssert.True(match.Hero.AttackSlots150 is null, "her record's slots");
        TestAssert.True(match.Cast(1, match.Hero), "Eclipse casts");
        match.Advance(0.5);
        TestAssert.True(match.Hero.AttackSlots150 is { } slots && slots.Normal.SequenceEqual([3]), "the fourth slot");
        match.Advance(4.0);
        TestAssert.True(match.Hero.AttackSlots150 is null, "her record's slots again");
        NoFailure(match);
    }

    [Check("authored150.irelia-takes-the-second-glow-off-with-the-first")]
    public static void IreliaGlow()
    {
        using var match = Arena("Irelia", 1500);
        for (var cast = 1; cast <= 2; cast++)
        {
            match.Refill();
            TestAssert.True(match.Cast(1, match.Hero), $"Hiten Style casts ({cast})");
            match.Advance(8.0); // the charge runs out after 6 s and the glow comes on
            TestAssert.Equal(cast, Ids(match, "irelia_hitenStlye_passive_glow_end.troy").Count, "the glow comes on each time the charge ends");
        }
        TestAssert.Equal(1, Ids(match, "irelia_hitenStlye_passive_glow_end.troy").Count(id => !match.Log.Killed.Contains(id)), "one glow stays");
        NoFailure(match);
    }

    [Check("authored150.lulu-wild-growth-draws-its-slow-twice-a-second-and-leaves-it")]
    public static void LuluGrowth()
    {
        using var match = Arena("Lulu", 200);
        TestAssert.True(match.Cast(3, match.Hero), "Wild Growth casts");
        match.Advance(2.3);
        var drawn = match.Log.EffectCalls.Where(call => string.Equals(call.Name, "lulu_r_slow_trigger_units.troy", StringComparison.OrdinalIgnoreCase)).ToList();
        TestAssert.True(drawn.Count is >= 3 and <= 5, $"about twice a second ({drawn.Count} in 2.3 s)");
        TestAssert.False(drawn.Any(call => match.Log.Killed.Contains(call.Id)), "none is taken off");
        NoFailure(match);
    }

    [Check("authored150.hecarim-onslaught-shows-the-terror-over-the-fleeing-enemy")]
    public static void HecarimTerror()
    {
        using var match = Arena("Hecarim", 800);
        TestAssert.True(match.Cast(3, at: match.Foe.Position), "Onslaught of Shadows casts");
        match.Advance(1.2);
        var terror = match.Log.EffectCalls.Where(call => string.Equals(call.Name, "GlobalTerrify.troy", StringComparison.OrdinalIgnoreCase)).ToList();
        TestAssert.Equal(1, terror.Count, "one terror effect");
        TestAssert.Equal(match.Foe.NetId, terror[0].Bind, "on the fleeing enemy");
        match.Advance(2.0);
        TestAssert.True(match.Log.Killed.Contains(terror[0].Id), "gone with the flee");
        NoFailure(match);
    }

    [Check("authored150.fox-fire-and-pale-cascade-sound-as-they-run-out")]
    public static void OrbsRunOut()
    {
        // Riot's 1.0.0.150/151 replays: with a flame or an orb left when the time is up (Diana: 119 of 119 ends at 4 s, no other end).
        foreach (var champion in new[] { "Ahri", "Diana" })
        {
            using var match = Arena(champion, 3000);
            TestAssert.True(match.Cast(1, match.Hero), $"{champion}'s W casts");
            match.Advance(3.0);
            TestAssert.Equal(0, Ids(match, "Ahri_foxfire_obd-sound.troy").Count, $"{champion}: nothing while they turn");
            match.Advance(3.0);
            TestAssert.Equal(1, Ids(match, "Ahri_foxfire_obd-sound.troy").Count, $"{champion}: the sound once they run out");
            NoFailure(match);
        }
    }

    [Check("authored150.flash-draws-two-bursts-where-the-champion-leaves")]
    public static void FlashEffects()
    {
        // Riot's 1.0.0.150/151 replays, 1 796 Flashes: summoner_flashback.troy twice at the start, every effect aimed at the arrival.
        using var match = Arena("Annie", 3000);
        match.Hero.SummonerSpells = ["SummonerFlash", "SummonerDot"];
        var start = match.Hero.Position;
        TestAssert.True(match.Runtime.Spells.HandleCastRequest(match.Hero, new SpellCastRequest(0, true, new Position3(start.X, 0, start.Z + 300),
            new Position3(start.X, 0, start.Z + 300), 0), match.Now), "Flash casts");
        match.Advance(0.2);
        var end = match.Hero.Position;
        TestAssert.True(Math.Abs(end.Z - start.Z) > 200, "the champion moved");
        foreach (var (name, count) in new[] { ("summoner_flashback.troy", 2), ("Summoner_Cast.troy", 1), ("summoner_flash.troy", 2) })
        {
            var drawn = match.Log.EffectCalls.Where(call => string.Equals(call.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            TestAssert.Equal(count, drawn.Count, name);
            foreach (var call in drawn)
            {
                TestAssert.Near(start.Z, call.Source!.Value.Z, 1.0, name + " stands at the start");
                TestAssert.True(Math.Abs(call.TargetPoint!.Value.Z - end.Z) < 40, name + " aims at the arrival");
            }
        }
        NoFailure(match);
    }

    [Check("authored150.brand-second-attack-runs-its-own-script")]
    public static void BrandAttacks()
    {
        // Riot's servers: BrandBasicAttack marks the chest (245 of 245), BrandBasicAttack2 the spine (85 of 85).
        using var match = Arena("Brand", 400);
        match.Hero.CritChance = 0;
        match.Hero.HeroAutoAcquire = true;
        match.Hero.AttackTarget = match.Foe.NetId;
        match.Advance(25.0);
        var bones = match.Log.EffectCalls.Where(call => string.Equals(call.Name, "BrandBasicAttack_tar.troy", StringComparison.OrdinalIgnoreCase))
            .Select(call => call.Bone).ToHashSet(StringComparer.OrdinalIgnoreCase);
        TestAssert.True(bones.SetEquals(["C_BUFFBONE_GLB_CHEST_LOC", "Spine"]), $"both bones ({string.Join(", ", bones)})");
        NoFailure(match);
    }

    [Check("authored150.hecarim-two-rampage-stacks-light-the-weapon-twice")]
    public static void HecarimGlow()
    {
        using var match = Arena("Hecarim", 200);
        TestAssert.True(match.Cast(0, match.Hero), "Rampage casts");
        match.Advance(1.0);
        TestAssert.Equal(0, Ids(match, "Hecarim_Q_buf.troy").Count, "one stack lights nothing");
        match.Refill();
        TestAssert.True(match.Cast(0, match.Hero), "the second Rampage casts");
        match.Advance(0.51);
        TestAssert.Equal(1, Ids(match, "Hecarim_Q_buf.troy").Count, "the first stack's glow within half a second");
        match.Advance(0.35);
        var glows = Ids(match, "Hecarim_Q_buf.troy").Concat(Ids(match, "hecarim_headless_q_weapon_buf.troy")).ToList();
        TestAssert.Equal(4, glows.Count, "the second stack's glow half a second later, each with the headless one");
        match.Advance(4.0);
        TestAssert.Equal(4, Ids(match, "Hecarim_Q_buf.troy").Count + Ids(match, "hecarim_headless_q_weapon_buf.troy").Count, "and no more");
        TestAssert.False(glows.Any(match.Log.Killed.Contains), "lit while the stacks last");
        match.Advance(2.5);
        TestAssert.True(glows.All(match.Log.Killed.Contains), "out with the stacks");
        NoFailure(match);
    }

    [Check("authored150.lulu-whimsy-plays-its-clip-on-an-ally-only-and-lets-it-go")]
    public static void LuluWhimsyClip()
    {
        using var match = Arena("Lulu", 400);
        TestAssert.True(match.Cast(1, match.Foe), "Whimsy on the enemy casts");
        match.Advance(0.2);
        TestAssert.False(match.Foe.Buffs.Any(buff => buff.Name == "LuluWTwo"), "the polymorph waits its windup");
        match.Advance(0.6);
        TestAssert.True(match.Foe.Buffs.Any(buff => buff.Name == "LuluWTwo"), "and lands");
        TestAssert.False(match.Log.Animations.Any(line => line.EndsWith(" Spell2")), "no clip from the server");
        match.Refill();
        TestAssert.True(match.Cast(1, match.Hero), "Whimsy on herself casts");
        match.Advance(0.1);
        TestAssert.True(match.Log.Animations.Any(line => line.EndsWith(" Spell2")), "the server plays the clip");
        TestAssert.True(match.Hero.Buffs.Any(buff => buff.Name == "UnlockAnimation"), "with a timed unlock");
        match.Advance(0.7);
        TestAssert.False(match.Hero.Buffs.Any(buff => buff.Name == "UnlockAnimation"), "0.5 to 0.77 s later");
        NoFailure(match);
    }

    [Check("authored150.garen-courage-glow-goes-with-the-shield")]
    public static void GarenCourageGlow()
    {
        using var match = Arena("Garen", 800);
        TestAssert.True(match.Cast(1, match.Hero), "Courage casts");
        match.Advance(1.0);
        var glow = Ids(match, "garen_commandingPresence_unit_buf_self.troy");
        TestAssert.Equal(1, glow.Count, "the shield's glow");
        TestAssert.False(match.Log.Killed.Contains(glow[0]), "lit while it lasts");
        match.Advance(6.0);
        TestAssert.True(match.Log.Killed.Contains(glow[0]), "gone with it");
        NoFailure(match);
    }

    [Check("authored150.lux-second-press-of-lucent-singularity-costs-nothing")]
    public static void LuxDetonation()
    {
        using var match = Arena("Lux", 600);
        TestAssert.True(match.Cast(2, match.Foe), "Lucent Singularity casts");
        match.Advance(1.0);
        var held = match.Hero.Mana;
        TestAssert.True(match.Cast(2, match.Hero), "the detonation casts");
        match.Advance(0.1);
        TestAssert.True(match.Hero.Mana >= held, "no mana for the second press");
        match.Refill();
        match.Advance(12.0);
        held = match.Hero.Mana;
        TestAssert.True(match.Cast(2, match.Foe), "the next singularity casts");
        match.Advance(0.3);
        TestAssert.True(match.Hero.Mana < held, "and costs again");
        NoFailure(match);
    }

    [Check("authored150.jayce-leap-reticle-goes-at-the-landing")]
    public static void JayceReticle()
    {
        using var match = Arena("Jayce", 400);
        TestAssert.True(match.Cast(0, match.Foe), "To the Skies casts");
        match.Advance(0.2);
        var reticle = Ids(match, "jayce_jump_reticle.troy");
        TestAssert.Equal(1, reticle.Count, "one reticle");
        TestAssert.False(match.Log.Killed.Contains(reticle[0]), "shown during the leap");
        match.Advance(0.6);
        TestAssert.True(match.Log.Killed.Contains(reticle[0]), "gone at the landing");
        NoFailure(match);
    }

    [Check("network.150-an-effect-created-and-killed-in-one-flush-is-not-sent")]
    public static void UnseenEffect()
    {
        var create = new byte[6 + 19 + 2 * 56];
        create[0] = 0x85;
        create[5] = 1;
        create[6 + 18] = 2;
        BitConverter.TryWriteBytes(create.AsSpan(6 + 19 + 4), 11u);
        BitConverter.TryWriteBytes(create.AsSpan(6 + 19 + 56 + 4), 12u);
        static byte[] Kill(uint id)
        {
            var kill = new byte[9];
            kill[0] = 0x37;
            BitConverter.TryWriteBytes(kill.AsSpan(5), id);
            return kill;
        }
        var other = new byte[] { 0x5E, 0, 0, 0, 0 };
        var sent = Amberline.Network.Protocol.Patch150Batch.GroupEffects([create, Kill(11), Kill(9), other]);
        TestAssert.Equal(1, sent.Count(packet => packet[0] == 0x37), "only the kill of the older effect");
        var effects = sent.Single(packet => packet[0] == 0x85);
        TestAssert.Equal(6 + 19 + 56, effects.Length, "one effect left");
        TestAssert.Equal(12u, BitConverter.ToUInt32(effects, 6 + 19 + 4), "the one that lives");
        sent = Amberline.Network.Protocol.Patch150Batch.GroupEffects([create, Kill(11), Kill(12), other]);
        TestAssert.Equal(1, sent.Count, "nothing but the last packet");
    }
}
