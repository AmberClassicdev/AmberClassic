using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Effects measured in the 1.0.0.132 replays (264 games recorded on Riot's servers; effect packet 0x8D, one group per name hash, flags 0x20 for a
/// script's BBSpellEffectCreate and 0 for the default hit pass of the spell's inibin).
/// </summary>
public static class ReplayEffectChecks
{
    // Hungering Strike's TargetExecute creates Master Yi's Meditate_eff.troy bound to Warwick, target object the unit he hits. Replays: seen
    // (flags 0x20, target-object netid the Q's target, bind netid Warwick) within 1 s of 2207 of Warwick's 2284 Hungering Strike casts in 45 games.
    [Check("scripting.replay-fx-warwick-hungering-strike-sends-the-meditate-effect")]
    public static void HungeringStrikeSendsTheMeditateEffect()
    {
        using var match = new Match("Warwick", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(200, 0);
        var own = Observe(match, Team.Order, match.Hero);
        var enemy = Observe(match, Team.Chaos, match.Foe, id: 9002);
        match.Advance(0.2);
        TestAssert.True(match.Cast(0, match.Foe), "Hungering Strike is cast: " + match.CanCast(0).Reason);
        match.Advance(0.5);
        foreach (var (client, wire) in new[] { ("Warwick's", own), ("the enemy's", enemy) })
        {
            var packets = wire.Packets.Select(item => item.Packet).ToArray();
            TestAssert.Equal(1, packets.Count(packet => EffectNamed(packet, "Meditate_eff")), $"{client} client gets Meditate_eff once");
            TestAssert.True(packets.Any(packet => EffectNamed(packet, "HungeringStrike_tar")), $"{client} client gets the Q's own hit effect");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // The default hit pass (the inibin's HitEffectName under HaveHitEffect, sent as 0x8D with flags 0) runs only for a script with a
    // TargetExecute hook. Replays: all 91 cast spells with HaveHitEffect and TargetExecute show it; none of the 30 without TargetExecute does, over
    // 35 937 casts. RenektonCleave (SelfExecute only) names Akali's akali_shadowSwipe_tar: 0 packets in 2974 casts over the 44 games without Akali.
    [Check("scripting.replay-fx-renekton-cull-the-meek-sends-no-akali-hit-effect")]
    public static void CullTheMeekSendsNoAkaliHitEffect()
    {
        using var match = new Match("Renekton", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        var own = Observe(match, Team.Order, match.Hero);
        var enemy = Observe(match, Team.Chaos, match.Foe, id: 9002);
        match.Advance(0.2);
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(0), "Cull the Meek is cast: " + match.CanCast(0).Reason);
        match.Advance(0.5);
        TestAssert.True(match.Foe.Health < health, "fixture: the Q hits Orianna");
        foreach (var (client, wire) in new[] { ("Renekton's", own), ("the enemy's", enemy) })
        {
            var packets = wire.Packets.Select(item => item.Packet).ToArray();
            TestAssert.Equal(0, packets.Count(packet => EffectNamed(packet, "akali_shadowSwipe_tar")), $"{client} client gets no akali_shadowSwipe_tar");
            TestAssert.True(packets.Any(packet => EffectNamed(packet, "RenektonCleave_trail", "renektoncleave_trail_rage")),
                $"{client} client still gets the Q's own trail");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // The control: AkaliShadowSwipe has the same inibin hit fields (akali_shadowSwipe_tar) and a TargetExecute hook. Replays: 3849 flags-0 packets
    // bound to the units hit, on 1581 of Akali's 1713 Crescent Slash casts (20 games).
    [Check("scripting.replay-fx-akali-crescent-slash-keeps-its-hit-effect")]
    public static void CrescentSlashKeepsItsHitEffect()
    {
        using var match = new Match("Akali", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        var own = Observe(match, Team.Order, match.Hero);
        match.Advance(0.2);
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(2), "Crescent Slash is cast: " + match.CanCast(2).Reason);
        match.Advance(0.5);
        TestAssert.True(match.Foe.Health < health, "fixture: the E hits Orianna");
        TestAssert.Equal(1, own.Packets.Count(item => EffectNamed(item.Packet, "akali_shadowSwipe_tar")), "Akali's client gets akali_shadowSwipe_tar once");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // Two effects stored under one variable: the script keeps the second id only, and Riot's server never ends the first. Replays (killed of
    // created): FizzJump's jump 0 of 661, GarenDefense's two 0 of 272, GarenJusticePreCast's cast 0 of 183, RivenMartyr's cast effects 0 of 1223 and
    // 0 of 1424 (its weapon effect, the last id, 1205 of 1423), EmpowerTwo's first weapon effect 0 of 4869 (the second 4380 of 4428).
    [Check("scripting.replay-fx-an-effect-whose-id-the-script-overwrites-is-never-killed")]
    public static void AnEffectWhoseIdTheScriptOverwritesIsNeverKilled()
    {
        foreach (var (champion, slot, distance, lost, kept) in new[]
        {
            ("Garen", 3, 200.0, new[] { "garen_damacianJustice_cas_instant" }, "garen_damacianJustice_cas_sword"),
            ("Riven", 1, 125.0, ["exile_W_cast_01", "exile_W_cast_02"], "exile_W_weapon_cas"),
            ("Jax", 1, 125.0, ["armsmaster_empower_self_01"], "armsmaster_empower_buf"),
        })
        {
            using var match = new Match(champion, foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(3);
            match.Refill();
            match.Foe.Position = match.Hero.Position + new Position2(distance, 0);
            var own = Observe(match, Team.Order, match.Hero);
            match.Advance(0.2);
            TestAssert.True(match.Cast(slot, slot == 3 ? match.Foe : match.Hero), $"{champion}'s spell is cast: " + match.CanCast(slot).Reason);
            if (champion == "Jax") TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "the empowered attack starts");
            match.Advance(12.0);
            var packets = own.Packets.Select(item => item.Packet).ToArray();
            var killed = packets.Where(packet => packet.Plaintext.Span[0] == FxPackets.KillOpcode)
                .Select(packet => BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[5..])).ToHashSet();
            uint[] Ids(string name) => packets.Where(packet => EffectNamed(packet, name))
                .Select(packet => BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[25..])).ToArray();
            foreach (var name in lost)
            {
                TestAssert.True(Ids(name).Length > 0, $"{name} is sent");
                TestAssert.True(Ids(name).All(id => !killed.Contains(id)), $"{name}, whose id the script lost, runs out on the client's clock");
            }
            TestAssert.True(Ids(kept).Length > 0 && Ids(kept).All(killed.Contains), $"{kept}, whose id the script kept, is killed by it");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }

    // A killing blow: the death packet, then the hit effect bound to the unit that died. Replays: Parrrley's hit effect 4570 times on a unit that died of
    // it, Primordial Burst's 74, Righteous Fury's nova 1143, each with flags 0, that unit as its bind, no target object and no bone.
    [Check("scripting.replay-fx-a-killing-blow-binds-its-hit-effect-to-the-dead-unit")]
    public static void AKillingBlowBindsItsHitEffectToTheDeadUnit()
    {
        foreach (var (champion, slot, effect, minion) in new[]
        {
            ("Gangplank", 0, "pirate_parley_tar", false), ("Gangplank", 0, "pirate_parley_tar", true), ("Veigar", 3, "permission_mana_flare_tar", false),
        })
        {
            using var match = new Match(champion, foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(3);
            match.Refill();
            match.Foe.Position = match.Hero.Position + new Position2(300, 0);
            var victim = minion ? LaneMinion(match, match.Hero.Position + new Position2(0, 300)) : match.Foe;
            var own = Observe(match, Team.Order, match.Hero);
            match.Advance(0.2);
            victim.Health = 5;
            TestAssert.True(match.Cast(slot, victim), $"{champion}'s spell is cast: " + match.CanCast(slot).Reason);
            match.Advance(1.5);
            TestAssert.False(victim.Alive, "fixture: the hit kills");
            var packets = own.Packets.Select(item => item.Packet).ToArray();
            var death = Array.FindIndex(packets, packet => packet.Plaintext.Span[0] is 0x62 or 0xA7 &&
                BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[1..]) == victim.NetId);
            var hit = Array.FindIndex(packets, packet => EffectNamed(packet, effect));
            TestAssert.True(death >= 0 && hit > death, $"{effect} follows the death packet (death {death}, effect {hit})");
            var span = packets[hit].Plaintext.Span;
            TestAssert.Equal((0, 0u, 0u, victim.NetId), ((int)BinaryPrimitives.ReadUInt16LittleEndian(span[10..]),
                BinaryPrimitives.ReadUInt32LittleEndian(span[16..]), BinaryPrimitives.ReadUInt32LittleEndian(span[21..]),
                BinaryPrimitives.ReadUInt32LittleEndian(span[29..])), $"{effect}: flags 0, no bone, no target object, bound to the dead unit");
        }
    }

    // Every effect a script creates has the flags bit 0x20 (1 538 794 of 1 538 794), so the client runs it off the screen and in fog and it ends on time;
    // the default hit pass has flags 0 (577 229 of 577 229). The jungle buffs' own effects have it too (6356 blue, 5845 red).
    [Check("scripting.replay-fx-a-script-effect-runs-off-screen-and-a-hit-effect-has-no-flag")]
    public static void AScriptEffectRunsOffScreenAndAHitEffectHasNoFlag()
    {
        foreach (var (champion, slot, scripted, hit) in new (string, int, string, string?)[]
        {
            ("Twitch", 0, "twitch_invis_cas", null), ("Swain", 2, "swain_torment_marker", "swain_torment_tar"),
        })
        {
            var packets = CastPackets(champion, slot, 2.0, targeted: champion == "Swain");
            TestAssert.True(packets.Any(packet => EffectNamed(packet, scripted)), $"{champion}: {scripted} is sent");
            foreach (var packet in packets.Where(packet => EffectNamed(packet, scripted)))
                TestAssert.Equal(0x20, Flags(packet), $"{scripted}: flags");
            if (hit is null) continue;
            TestAssert.True(packets.Any(packet => EffectNamed(packet, hit) && Flags(packet) == 0), $"{champion}: the hit effect {hit} keeps flags 0");
        }
    }

    private static PlaintextPacket[] CastPackets(string champion, int slot, double seconds, bool targeted = false, double distance = 150)
    {
        using var match = new Match(champion, foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(3);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(distance, 0);
        match.Foe.MaxHealth = match.Foe.Health = 90000;
        var own = Observe(match, Team.Order, match.Hero);
        match.Advance(0.2);
        TestAssert.True(targeted ? match.Cast(slot, match.Foe) : match.Cast(slot, at: match.Foe.Position), $"{champion}'s spell is cast: " + match.CanCast(slot).Reason);
        match.Advance(seconds);
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        return own.Packets.Select(item => item.Packet).ToArray();
    }

    private static int Flags(PlaintextPacket packet) => BinaryPrimitives.ReadUInt16LittleEndian(packet.Plaintext.Span[10..]);

    // FollowsGroundTilt is 0x40: Kog'Maw's ooze 4679 of 4679, Nocturne's path 13 455 of 13 455. FacesTarget is 0x80 also without a target object:
    // Riven's first two Q detonations 1362 of 1362, and not the third.
    [Check("scripting.replay-fx-ground-tilt-and-facing-flags-reach-the-wire")]
    public static void GroundTiltAndFacingFlagsReachTheWire()
    {
        foreach (var (champion, slot, effect, flags) in new[]
        {
            ("KogMaw", 2, "KogMawVoidOoze_green", 0x60), ("Nocturne", 0, "NocturneDuskbringer_path_green", 0x60), ("Riven", 0, "exile_Q_01_detonate", 0xA0),
        })
        {
            var sent = CastPackets(champion, slot, 1.5).Where(packet => EffectNamed(packet, effect)).ToArray();
            TestAssert.True(sent.Length > 0, $"{effect} is sent");
            foreach (var packet in sent) TestAssert.Equal(flags, Flags(packet), $"{effect}: flags");
        }
    }

    // An effect created and removed in the same step is not sent at all. Jax's empowered hit creates EmpowerTwoHit_tar twice under one id variable and the
    // end of the buff removes the second: one effect per hit in the replays (1361 of 1362), killed 40 times in 1362 and never at once.
    [Check("scripting.replay-fx-an-effect-created-and-removed-in-one-step-is-not-sent")]
    public static void AnEffectCreatedAndRemovedInOneStepIsNotSent()
    {
        using var match = new Match("Jax", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(3);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        match.Foe.MaxHealth = match.Foe.Health = 90000;
        var own = Observe(match, Team.Order, match.Hero);
        match.Advance(0.2);
        TestAssert.True(match.Cast(1, match.Hero), "Empower is cast: " + match.CanCast(1).Reason);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "the empowered attack starts");
        match.Advance(3.0);
        var packets = own.Packets.Select(item => item.Packet).ToArray();
        var created = packets.Where(packet => EffectNamed(packet, "EmpowerTwoHit_tar"))
            .Select(packet => BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[25..])).ToArray();
        TestAssert.Equal(1, created.Length, "one effect for the hit");
        TestAssert.False(packets.Any(packet => packet.Plaintext.Span[0] == FxPackets.KillOpcode &&
            created.Contains(BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[5..]))), "and it runs out on the client's clock");
    }

    // AhriFoxFire's OnBuffDeactivate plays its end sound when the buff's remaining time is under -0.001, that is when it ran out. Replays: 276 of the 282
    // fox-fires that ran their 5 seconds, 0 of the 2372 whose flames were all spent before.
    [Check("scripting.replay-fx-ahri-fox-fire-plays-its-end-sound-when-it-runs-out")]
    public static void FoxFirePlaysItsEndSoundWhenItRunsOut()
    {
        foreach (var (distance, count) in new[] { (3000.0, 1), (300.0, 0) })
        {
            using var match = new Match("Ahri", foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(3);
            match.Refill();
            match.Foe.Position = match.Hero.Position + new Position2(distance, 0);
            match.Foe.MaxHealth = match.Foe.Health = 90000;
            var own = Observe(match, Team.Order, match.Hero);
            match.Advance(0.2);
            TestAssert.True(match.Cast(1, match.Hero), "Fox-Fire is cast: " + match.CanCast(1).Reason);
            match.Advance(6.0);
            var sounds = own.Packets.Select(item => item.Packet).Where(packet => EffectNamed(packet, "Ahri_foxfire_obd-sound")).ToArray();
            TestAssert.Equal(count, sounds.Length, $"foe at {distance}: the end sound");
            foreach (var packet in sounds) TestAssert.Equal(0x20, Flags(packet), "a script's effect");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }

    // Attack swings follow the rule of the cast spells: the default hit pass runs for an attack spell whose script has TargetExecute. Replays, on the
    // recorder's attack hits: Corki 537 of 537, Lee Sin 3919 of 3927 and 0 of his 231 critical swings (LeeSinCritAttack has no script), Ashe 2 of 921
    // (no attack script at all). The effect goes after the 0x69.
    [Check("scripting.replay-fx-a-scripted-basic-attack-sends-its-hit-effects")]
    public static void AScriptedBasicAttackSendsItsHitEffects()
    {
        foreach (var (champion, crit, effects) in new (string, bool, string[])[]
        {
            ("Corki", false, ["corki_basicAttack_tar", "globalhit_physical"]), ("Corki", true, ["corki_basicAttack_tar", "globalhit_physical"]),
            ("KogMaw", false, ["globalhit_physical"]), ("Ezreal", false, ["globalhit_physical"]), ("Annie", false, ["globalhit_physical"]),
            ("LeeSin", false, ["minotaurbasicattack_tar"]), ("LeeSin", true, []), ("Ashe", false, []), ("Brand", false, []),
        })
        {
            var sent = Swing(champion, crit ? BasicAttackOutcome.Critical : BasicAttackOutcome.Normal);
            foreach (var packets in sent)
            {
                var drawn = packets.Where(packet => packet.Plaintext.Span[0] == 0x8D && Flags(packet) == 0).ToArray();
                TestAssert.Equal(effects.Length, drawn.Length, $"{champion}, critical {crit}: effects of the hit pass");
                foreach (var effect in effects)
                    TestAssert.Equal(1, drawn.Count(packet => EffectNamed(packet, effect)), $"{champion}, critical {crit}: {effect}");
                if (effects.Length > 0)
                    TestAssert.True(Array.FindIndex(packets, packet => packet.Plaintext.Span[0] == 0x69) < Array.IndexOf(packets, drawn[0]) &&
                                    packets.Any(packet => packet.Plaintext.Span[0] == 0x69), $"{champion}: after the damage");
            }
        }
    }

    // An attack a buff's BBOverrideAutoAttack replaced follows the same rule. Replays, on the recorder's hits: Kayle's Righteous Fury 278 of 278, Frost
    // Arrow 162 of 162, Toxic Shot 462 of 465.
    [Check("scripting.replay-fx-an-override-attack-sends-its-hit-effects")]
    public static void AnOverrideAttackSendsItsHitEffects()
    {
        foreach (var (champion, slot, spell) in new[] { ("Kayle", 2, "JudicatorRighteousFuryAttack"), ("Ashe", 0, "FrostArrow"), ("Teemo", -1, "ToxicShotAttack") })
        {
            using var match = new Match(champion, foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(3);
            match.Refill();
            match.Foe.Position = match.Hero.Position + new Position2(150, 0);
            match.Foe.MaxHealth = match.Foe.Health = 90000;
            var own = Observe(match, Team.Order, match.Hero);
            match.Advance(0.5);
            if (slot >= 0) TestAssert.True(match.Cast(slot, match.Hero), $"{champion}'s spell is cast: " + match.CanCast(slot).Reason);
            match.Advance(0.5);
            TestAssert.Equal(spell, match.Hero.ScriptAttackOverride?.SpellName, "fixture: the override");
            var before = own.Packets.Count;
            match.Hero.AttackCooldown = 0.0;
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe, new AttackRolls(1.0, 1.0, 1.0)), $"{champion} swings");
            match.Advance(1.2);
            var data = match.Runtime.Spells.Data.Spell(spell, 5);
            var expected = new[] { data.DefaultHitEffect?.Effect, data.DefaultAfterEffect }.OfType<string>().ToArray();
            TestAssert.True(expected.Length > 0, "fixture: the inibin names an effect");
            var packets = own.Packets.Skip(before).Select(item => item.Packet).Where(packet => packet.Plaintext.Span[0] == 0x8D && Flags(packet) == 0).ToArray();
            TestAssert.Equal(expected.Length, packets.Length, $"{spell}: effects of the hit pass");
            foreach (var effect in expected)
                TestAssert.True(packets.Any(packet => EffectNamed(packet, effect[..effect.LastIndexOf('.')])), $"{spell}: {effect}");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }

    // Each attack slot draws its own inibin's effects: PantheonBasicAttack has no after effect, PantheonBasicAttack2 has bloodslash (78 of his 196 hits).
    [Check("scripting.replay-fx-the-second-attack-slot-draws-its-own-effects")]
    public static void TheSecondAttackSlotDrawsItsOwnEffects()
    {
        var swings = Swing("Pantheon", BasicAttackOutcome.Normal, count: 20);
        var slots = swings.Select(packets => packets.First(packet => packet.Plaintext.Span[0] is 0x0D or 0x1D).Plaintext.Span[14]).ToArray();
        TestAssert.Equal(2, slots.Distinct().Count(), "fixture: both slots were rolled");
        for (var i = 0; i < swings.Length; i++)
        {
            TestAssert.Equal(1, swings[i].Count(packet => EffectNamed(packet, "globalhit_physical") && Flags(packet) == 0), "the hit effect");
            TestAssert.Equal(slots[i] == 0x41 ? 1 : 0, swings[i].Count(packet => EffectNamed(packet, "BloodSlash") && Flags(packet) == 0),
                $"slot 0x{slots[i]:X2}: the after effect");
        }
    }

    // A missed or dodged swing draws them too: 26 of 26 (0x69 types 0x85 and 0x82) for the champions with an attack script.
    [Check("scripting.replay-fx-an-avoided-scripted-attack-sends-its-hit-effects")]
    public static void AnAvoidedScriptedAttackSendsItsHitEffects()
    {
        foreach (var (champion, count) in new[] { ("Ezreal", 1), ("Ashe", 0) })
            TestAssert.Equal(count, Swing(champion, BasicAttackOutcome.Dodge)[0].Count(packet => packet.Plaintext.Span[0] == 0x8D && Flags(packet) == 0),
                $"{champion}'s dodged swing");
    }

    /// <summary>What the attacker's client gets for each of <paramref name="count"/> swings at a foe beside him.</summary>
    private static PlaintextPacket[][] Swing(string champion, BasicAttackOutcome outcome, int count = 1)
    {
        using var match = new Match(champion, foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        match.Foe.MaxHealth = match.Foe.Health = 90000;
        var own = Observe(match, Team.Order, match.Hero);
        match.Advance(0.2);
        var swings = new PlaintextPacket[count][];
        for (var i = 0; i < count; i++)
        {
            var before = own.Packets.Count();
            match.Hero.AttackCooldown = 0.0;
            match.Hero.CritChance = outcome == BasicAttackOutcome.Critical ? 1.0 : 0.0;
            match.Foe.Dodge = outcome == BasicAttackOutcome.Dodge ? 1.0 : 0.0;
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe,
                new AttackRolls(outcome == BasicAttackOutcome.Critical ? 0.0 : 1.0, outcome == BasicAttackOutcome.Dodge ? 0.0 : 1.0, 1.0)), $"{champion} swings");
            match.Advance(1.2);
            swings[i] = own.Packets.Skip(before).Select(item => item.Packet).ToArray();
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        return swings;
    }

    // Effects the shipped scripts create and Riot's server never sends: JaxDodger 0 in 2374 casts, voidflash 0 in 1289, KogMawVoidOoze_tar 0 in 503,
    // Leblanc_displacement_blink_target 0 in 749, swain_torment_tar 0 with flags 0x20 in 447 (the default hit pass sends its own, flags 0),
    // xenZiou_battle_cry_weapon_01 0 in 908 of Wukong's Crushing Blows. Xin Zhao's own Battle Cry keeps it.
    [Check("scripting.replay-fx-effects-the-replays-never-show-are-not-sent")]
    public static void EffectsTheReplaysNeverShowAreNotSent()
    {
        foreach (var (champion, slot, never, still) in new[]
        {
            ("Jax", 2, "JaxDodger", "JaxDodger"), ("Malzahar", 0, "voidflash", "voidportal_green"), ("KogMaw", 2, "KogMawVoidOoze_tar", "KogMawVoidOoze_green"),
            ("Leblanc", 1, "Leblanc_displacement_blink_target", "LeBlanc_Displacement_Yellow_mis"), ("Swain", 2, "swain_torment_tar", "swain_torment_marker"),
            ("MonkeyKing", 0, "xenZiou_battle_cry_weapon_01", "xenZiou_battle_cry_weapon_01"),
        })
        {
            var packets = CastPackets(champion, slot, 2.0, targeted: champion == "Swain");
            TestAssert.Equal(0, packets.Count(packet => EffectNamed(packet, never) && Flags(packet) != 0), $"{champion}: {never} is not sent by the script");
            if (never != still) TestAssert.True(packets.Any(packet => EffectNamed(packet, still)), $"{champion}: {still} still is");
            if (champion == "Swain") TestAssert.Equal(1, packets.Count(packet => EffectNamed(packet, never)), "Torment's own hit effect is sent once");
        }
        TestAssert.True(CastPackets("XinZhao", 1, 2.0).Any(packet => EffectNamed(packet, "xenZiou_battle_cry_weapon_01")), "Xin Zhao's Battle Cry keeps its weapon effect");
    }

    // KarmaSpiritBond (an ally) passes the team it stored; KarmaSpiritBondC (an enemy) passes a name it never set, with a sight of 10, so its sound goes to
    // nobody. Replays (5 games with Karma): 144 sounds, all on allies, 0 on 46 enemies. The bond's other effects are sent both ways.
    [Check("scripting.replay-fx-an-effect-with-a-sight-and-no-team-is-not-sent")]
    public static void AnEffectWithASightAndNoTeamIsNotSent()
    {
        foreach (var enemy in new[] { true, false })
        {
            using var match = new Match("Karma", foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(3);
            match.Refill();
            match.Foe.Position = match.Hero.Position + new Position2(300, 0);
            match.Ally.Position = match.Hero.Position + new Position2(0, 300);
            var own = Observe(match, Team.Order, match.Hero);
            var other = Observe(match, Team.Chaos, match.Foe, id: 9002);
            match.Advance(0.2);
            TestAssert.True(match.Cast(1, enemy ? match.Foe : match.Ally), "Spirit Bond is cast: " + match.CanCast(1).Reason);
            match.Advance(1.0);
            foreach (var (wire, color) in new[] { (own, "Green"), (other, "Red") })
            {
                var packets = wire.Packets.Select(item => item.Packet).ToArray();
                TestAssert.Equal(enemy ? 0 : 1, packets.Count(packet => EffectNamed(packet, "KarmaSpiritBondSound" + color)), $"{color} sound, enemy {enemy}");
                TestAssert.Equal(0, packets.Count(packet => EffectNamed(packet, "KarmaSpiritBondSound" + (color == "Red" ? "Green" : "Red"))), "never the other side's");
                TestAssert.Equal(1, packets.Count(packet => EffectNamed(packet, "karma_spiritBond_ult_beam_teamID_" + (color == "Red" ? "enemy_red" : "ally_green"))), "the beam is sent");
                TestAssert.Equal(1, packets.Count(packet => EffectNamed(packet, "karma_spiritBond_indicator_impact")), "the impact is sent");
            }
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }

    // The other shipped creates of the same kind that a champion reaches. Replays (264 games): EmpowerTwoHit_tar 0 in 739 Leap Strikes that spent
    // Empower; Ahri_passive_tar 0 beside 161 heals of her Spirit Rush; Viktorb_red one per Augment: Death (10 of 10), where ViktorAugmentE and
    // CharScriptViktor each create it. Vladimir's (the end of his pool, 0 in 554) names a particle the client does not have.
    [Check("scripting.replay-fx-the-other-effects-with-a-sight-and-no-team-are-not-sent")]
    public static void TheOtherEffectsWithASightAndNoTeamAreNotSent()
    {
        static PlaintextPacket[] Run(string champion, double foeDistance, Action<Match> script)
        {
            using var match = new Match(champion, foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            match.Learn(3);
            match.Refill();
            match.Foe.Position = match.Hero.Position + new Position2(foeDistance, 0);
            match.Foe.MaxHealth = match.Foe.Health = 90000;
            var own = Observe(match, Team.Order, match.Hero);
            match.Advance(0.5);
            script(match);
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"{champion}: no script failed");
            return own.Packets.Select(item => item.Packet).ToArray();
        }
        static int Count(PlaintextPacket[] packets, string effect) => packets.Count(packet => EffectNamed(packet, effect));

        var leap = Run("Jax", 500, match =>
        {
            TestAssert.True(match.Cast(1), "Empower is cast: " + match.CanCast(1).Reason);
            match.Advance(0.2);
            TestAssert.True(match.Cast(0, match.Foe), "Leap Strike is cast: " + match.CanCast(0, match.Foe).Reason);
            for (var i = 0; i < 60 && Buff(match.Hero, "JaxEmpowerTwo") is not null; i++) match.Advance(Step);
            TestAssert.True(Buff(match.Hero, "JaxEmpowerTwo") is null, "fixture: the leap spends Empower");
            match.Runtime.Delivery.Flush();
        });
        TestAssert.Equal(0, Count(leap, "EmpowerTwoHit_tar"), "Leap Strike sends no Empower hit effect");

        var rush = Run("Ahri", 300, match =>
        {
            TestAssert.True(ScriptBuff(match.Runtime, match.Hero, "AhriSoulCrusher", 25000) is not null, "Essence Theft is ready");
            TestAssert.True(match.Cast(3, at: match.Hero.Position + new Position2(100, 0)), "Spirit Rush is cast: " + match.CanCast(3).Reason);
            match.Advance(2.0);
        });
        TestAssert.True(Count(rush, "Ahri_PassiveHeal") > 0, "Spirit Rush heals her");
        TestAssert.Equal(0, Count(rush, "Ahri_passive_tar"), "and sends no effect on its target");

        var augment = Run("Viktor", 3000, match =>
        {
            match.Hero.Inventory = [new InventorySlot(3198), null, null, null, null, null];
            match.Runtime.HeroStats.Refresh(match.Hero, push: false);
            match.Advance(1.0);
            TestAssert.True(Buff(match.Hero, "ViktorAugmentE") is not null, "fixture: the augment's buff is on Viktor");
        });
        TestAssert.Equal(1, Count(augment, "Viktorb_red"), "the red staff effect is sent once");
    }
}
