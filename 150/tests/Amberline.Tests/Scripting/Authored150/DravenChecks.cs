using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Draven plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships his scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts read (DravenSpinning, DravenFury, DravenDoubleShot, DravenRCast) and the release
/// guide's Wicked Blades (30 + 4 per level over 4 s) and Whirling Death (8% less per unit, 40% floor).
/// </summary>
public static class Authored150DravenChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Draven", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.Refill();
        return match;
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    [Check("scripting.authored150-draven-tooltips-show-the-spinning-axe-bonus")]
    public static void Tooltips()
    {
        using var match = Arena();
        match.Advance(0.8);
        var q = match.Hero.ScriptSpellTooltips[0];
        TestAssert.Near(0.85 * match.Hero.AttackDamage, q[0], 1e-3, $"Spinning Axe @f1@ is 85% (rank 5) of his total attack damage ({q[0]:0.00}, AD {match.Hero.AttackDamage:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-recall-sends-his-recall-sound")]
    public static void RecallSound()
    {
        // Riot's 1.0.0.151 replays: draven_recall_sound.troy on Draven 0.50-0.76 s after each Recall cast answer (29 recalls).
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 9000);
        var wire = Observe(match, match.Hero.Team, match.Hero);
        var start = match.Now;
        TestAssert.True(match.Cast(Amberline.Simulation.Spells.SpellSystem.RecallSlot, null, at: match.Hero.Position), "Recall casts");
        match.Advance(1.2);
        var sounds = wire.Packets.Where(p => EffectNamed(p.Packet, "draven_recall_sound", "draven_recall_sound.troy")).Select(p => p.At - start).ToList();
        TestAssert.Equal(1, sounds.Count, "one recall sound");
        TestAssert.True(sounds[0] >= 0.5 - 1e-6 && sounds[0] <= 0.8, $"0.5-0.8 s after the cast ({sounds[0]:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Draven");
        foreach (var name in new[] { "CharScriptDraven", "DravenSpinning", "DravenSpinningAttack", "DravenSpinningReturnCatch", "DravenDot", "DravenFury",
                     "DravenFuryBuff", "DravenDoubleShot", "DravenDoubleShotMissile", "DravenRCast", "DravenR", "DravenRDoublecast" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-draven-spinning-axe-hits-harder-bleeds-and-is-caught")]
    public static void SpinningAxe()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Hero), "Spinning Axe casts");
        match.Advance(0.1);
        TestAssert.True(Buff(match.Hero, "DravenSpinningAttack") is not null, "an axe is in hand");
        var ad = match.Hero.AttackDamage;
        match.Hero.HeroAutoAcquire = true;
        for (var i = 0; i < 40 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
        match.Hero.HeroAutoAcquire = false;
        match.Hero.Target = null;
        match.Foe.Position = new Position2(9000, 7000); // out of reach: no further attack spends the caught axe
        var first = HitsOn(match, "Foe").First();
        TestAssert.Near(ad * 1.85, first.Raw, 2.0, $"the axe attack deals 185% attack damage at rank 5 ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.True(Buff(match.Foe, "DravenDot") is not null, "Wicked Blades bleeds without a critical strike");
        TestAssert.True(Buff(match.Hero, "DravenSpinningReturnCatch") is not null, "the axe is in the air");
        match.Hero.SpellCooldowns[1] = 10;
        match.Advance(1.6);
        TestAssert.True(Buff(match.Hero, "DravenSpinningAttack") is not null, "Draven standing still catches the axe");
        TestAssert.Near(0, match.Hero.SpellCooldowns[1], 1e-6, "the catch resets Blood Rush");
        match.Advance(4.0);
        var bleed = HitsOn(match, "Foe").Where(hit => hit.Kind != "Basic").ToList();
        var ticks = match.Log.Hits.Where(line => line.Contains("->Foe ", StringComparison.Ordinal) && line.Contains("periodic=True", StringComparison.Ordinal)).ToList();
        TestAssert.Equal(4, ticks.Count, $"four bleed ticks ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(30 + 4 * match.Hero.Level, 4 * bleed.Last().Raw, 1.0, "the bleed totals 30 + 4 per level");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-new-bleed-takes-over-the-running-one")]
    public static void BleedCarriesOver()
    {
        // Riot's 1.0.0.149 replay: 8 and 8 dealt, a new crit, then four ticks of 12: the new bleed's 8 and a quarter of the 16 still owed.
        using var match = Arena();
        void Axe()
        {
            TestAssert.True(match.Cast(0, match.Hero), "Spinning Axe casts");
            match.Advance(0.1);
            match.Foe.Position = match.Hero.Position + new Position2(300, 0);
            var before = HitsOn(match, "Foe").Count(hit => hit.Kind == "Basic");
            match.Hero.HeroAutoAcquire = true;
            for (var i = 0; i < 60 && HitsOn(match, "Foe").Count(hit => hit.Kind == "Basic") == before; i++) match.Advance(0.05);
            match.Hero.HeroAutoAcquire = false;
            match.Hero.Target = null;
            match.Foe.Position = new Position2(9000, 7000);
        }
        List<double> Ticks() => HitsOn(match, "Foe").Where(hit => hit.Kind != "Basic").Select(hit => (double)hit.Raw).ToList();
        Axe();
        for (var i = 0; i < 60 && Ticks().Count < 2; i++) match.Advance(0.05);
        TestAssert.Equal(2, Ticks().Count, "two ticks of the first bleed");
        match.Hero.SpellCooldowns[0] = 0;
        Axe();
        var dealt = Ticks().Count;
        TestAssert.Equal(1, match.Foe.Buffs.Count(buff => buff.Name == "DravenDot"), "one bleed at a time");
        match.Advance(5);
        var ticks = Ticks();
        var each = (30 + 4 * match.Hero.Level) / 4.0;
        TestAssert.Equal(dealt + 4, ticks.Count, "four more ticks");
        TestAssert.Near(each + (4 - dealt) * each / 4, ticks[^1], 0.5, $"the damage still owed is spread over them ({string.Join(' ', ticks)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-spinning-axe-leads-a-moving-draven")]
    public static void SpinningAxeLeads()
    {
        // The axe lands where Draven will be after its flight (DravenSpinningReturn's MissileFixedTravelTime) if he keeps walking: he turns
        // north once his attack is thrown, and the landing point is his path's point that far ahead, not a spot beside him.
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Hero), "Spinning Axe casts");
        match.Advance(0.1);
        match.Foe.Position = match.Hero.Position + new Position2(540, 0);
        match.Hero.HeroAutoAcquire = true;
        match.Advance(match.Hero.AttackWindup + 0.15);
        TestAssert.Equal(0, HitsOn(match, "Foe").Count, "the axe attack is thrown, not landed yet");
        match.Hero.HeroAutoAcquire = false;
        // His player's own move order (wire order 2): it also ends the attack intent, which a route alone leaves to stop him.
        var order = new byte[22];
        order[0] = 0x76;
        order[5] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(1), match.Hero.NetId);
        BinaryPrimitives.WriteSingleLittleEndian(order.AsSpan(6), (float)match.Hero.Position.X);
        BinaryPrimitives.WriteSingleLittleEndian(order.AsSpan(14), (float)match.Hero.Position.Z + 3000);
        match.Runtime.Session.DispatchGameplay(1, 1, order, match.Runtime.Dependencies.Gameplay);
        Position2? atHit = null;
        for (var i = 0; i < 40 && atHit is null; i++)
        {
            match.Advance(1.0 / 30.0);
            if (HitsOn(match, "Foe").Count > 0) atHit = match.Hero.Position;
        }
        TestAssert.True(atHit is not null, $"the axe attack lands ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.True(Buff(match.Hero, "DravenSpinningReturnCatch") is not null, "the axe is in the air");
        var axe = match.Module.Buffs!.Find(match.Hero, "DravenSpinningReturnCatch")!;
        var vars = axe.Stacks.Count > 0 ? axe.Stacks[^1].Vars : axe.InstanceVars;
        var land = (Amberline.Scripting.BuildingBlocks.Runtime.BbTable)vars["LandPos"]!;
        var x = Convert.ToDouble(land["x"]);
        var z = Convert.ToDouble(land["z"]);
        var ahead = Math.Sqrt((x - atHit!.Value.X) * (x - atHit.Value.X) + (z - atHit.Value.Z) * (z - atHit.Value.Z));
        TestAssert.Near(match.Hero.Speed * 1.2, ahead, 30, $"1.2 s of walking ahead of him (speed {match.Hero.Speed}, hit at {atHit}, lands at {x}, {z})");
        TestAssert.True(z > atHit.Value.Z + 300, "along his path north, not 75 units ahead of where he faced");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-blood-rush-speed-fades")]
    public static void BloodRush()
    {
        using var match = Arena();
        match.Advance(0.3);
        var baseSpeed = match.Hero.Speed;
        var baseAttack = match.Hero.AttackSpeedMod;
        TestAssert.True(match.Cast(1, match.Hero), "Blood Rush casts");
        match.Advance(0.3);
        var early = match.Hero.Speed;
        match.Advance(1.0);
        var late = match.Hero.Speed;
        TestAssert.True(early > baseSpeed * 1.4, $"movement speed rises by up to 60% ({baseSpeed:0} -> {early:0})");
        TestAssert.True(late < early && late > baseSpeed, $"then fades ({early:0} -> {late:0})");
        TestAssert.True(match.Hero.AttackSpeedMod > baseAttack + 0.3, $"attack speed +40% ({baseAttack:0.00} -> {match.Hero.AttackSpeedMod:0.00})");
        match.Advance(2.0);
        TestAssert.Near(baseSpeed, match.Hero.Speed, 1.0, "movement speed back to normal");
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Draven Spell2", StringComparison.Ordinal)),
            "the instant cast's clip is played by the server: " + string.Join(" | ", match.Log.Animations));
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-stand-aside-damages-knocks-aside-and-slows")]
    public static void StandAside()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7500, 7040);
        TestAssert.True(match.Cast(2, match.Foe, at: new Position2(7600, 7000)), "Stand Aside casts");
        match.Advance(1.1);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count == 1, $"one hit ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(210, hits[0].Raw, 1.0, "210 + 0.5 bonus AD (no bonus) at rank 5");
        TestAssert.True(Buff(match.Foe, "DravenDoubleShotMissile") is not null, "the foe is slowed");
        // Riot's 1.0.0.150/151 servers: 170 square to the line of the throw, to the side the unit stands on.
        TestAssert.Near(7210, match.Foe.Position.Z, 6.0, "the foe is pushed 170 off the line");
        TestAssert.Near(7500, match.Foe.Position.X, 6.0, "and not along it");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-whirling-death-turns-on-a-champion")]
    public static void WhirlingDeath()
    {
        using var match = Arena(rank: 3);
        match.Foe.Position = new Position2(8000, 7000);
        TestAssert.True(match.Cast(3, match.Foe, at: new Position2(8000, 7000)), "Whirling Death casts");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "DravenRDoublecast") is not null, "the recast window is open");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, $"the foe is struck ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(375, hits[0].Raw, 1.0, "375 + 1.1 bonus AD (no bonus) at rank 3");
        TestAssert.True(Buff(match.Hero, "DravenRDoublecast") is null, "the champion hit turned the axes and closed the window");
        TestAssert.True(match.Hero.SpellCooldowns[3] > 80, $"the cooldown runs from the turn ({match.Hero.SpellCooldowns[3]:0.0})");
        TestAssert.True(hits.Count == 2, $"the axes strike again on their way back ({hits.Count} hits)");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-draven-whirling-death-recast-turns-the-axes")]
    public static void WhirlingDeathRecast()
    {
        using var match = Arena(rank: 1);
        match.Foe.Position = new Position2(7000, 9000);
        TestAssert.True(match.Cast(3, match.Foe, at: new Position2(9000, 7000)), "Whirling Death casts");
        match.Advance(1.3); // the recast is ready 0.75 s after the throw (0.5 s cast), as Riot's 151 server
        TestAssert.True(match.Cast(3, match.Hero, at: new Position2(9000, 7000)), $"the recast is allowed (cooldown {match.Hero.SpellCooldowns[3]:0.00})");
        match.Advance(0.7);
        TestAssert.True(Buff(match.Hero, "DravenRDoublecast") is null, "the recast closes the window");
        TestAssert.True(match.Hero.SpellCooldowns[3] > 100, $"the cooldown starts ({match.Hero.SpellCooldowns[3]:0.0})");
        match.Advance(2.0);
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }
    [Check("scripting.authored150-draven-clients-are-sent-the-returning-axe-and-its-marks")]
    public static void ReturningAxeIsSent()
    {
        // The returning axe is DravenSpinningReturn, a missile that homes on a unit: it is launched at a placemarker on the landing point, so
        // the clients get its missile packet (0x41 in the 132 numbering); the enemy's client is the one watched here, mark included.
        using var match = Arena();
        var foes = Observe(match, match.Foe.Team, match.Foe);
        TestAssert.True(match.Cast(0, match.Hero), "Spinning Axe casts");
        match.Advance(0.1);
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("spell1_spin_right", StringComparison.Ordinal)), "the axe spins in the right hand");
        match.Hero.HeroAutoAcquire = true;
        for (var i = 0; i < 40 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
        match.Hero.HeroAutoAcquire = false;
        match.Hero.Target = null;
        match.Hero.AttackTarget = null; // stop swinging: the next swing would spend the axe the moment it is caught
        match.Foe.Position = new Position2(7400, 7600);
        var hitAt = match.Now;
        match.Advance(0.1);
        bool Sent(dynamic wire, byte opcode, double since) => ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)wire.Packets)
            .Any(entry => entry.At >= since - 0.05 && entry.Packet.Plaintext.Span[0] == opcode);
        TestAssert.True(Sent(foes, 0x41, hitAt), "the enemy's client is sent the returning axe's missile");
        TestAssert.True(Sent(foes, 0x8D, hitAt), "the enemy's client is sent the landing mark");
        match.Advance(1.6);
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("spell1_Rarm_catch", StringComparison.Ordinal)), "the catch plays its clip");
        TestAssert.True(Buff(match.Hero, "DravenSpinningAttack") is not null, "the axe is caught");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }

    [Check("scripting.authored150-draven-whirling-death-tells-the-clients-where-it-turns")]
    public static void WhirlingDeathRetarget()
    {
        // The turn reaches the clients as ChangeMissileTarget (the server's 0xF7, 0xEB on the 150 wire): the new end of the line, ahead of
        // the axes. The slot is DravenRDoublecast while they fly out, an instant cast, and DravenRCast again once they turn.
        using var match = Arena(rank: 1);
        match.Foe.Position = new Position2(7000, 9000);
        var own = Observe(match, match.Hero.Team, match.Hero);
        TestAssert.True(match.Cast(3, match.Foe, at: new Position2(9000, 7000)), "Whirling Death casts");
        match.Advance(1.3);
        TestAssert.Equal("DravenRDoublecast", match.Module.SpellName(match.Hero, 3), "the slot is the recast while the axes fly");
        TestAssert.True(match.Cast(3, match.Hero), "the recast casts");
        match.Advance(0.1);
        TestAssert.Equal("DravenRCast", match.Module.SpellName(match.Hero, 3), "the slot is Whirling Death again at once");
        var retarget = own.Packets.Where(entry => entry.Packet.Plaintext.Span[0] == Amberline.Network.Protocol.SpellPackets.ChangeMissileTargetOpcode).ToList();
        TestAssert.Equal(1, retarget.Count, "one ChangeMissileTarget");
        var bytes = retarget[0].Packet.Plaintext.ToArray();
        TestAssert.Equal(21, bytes.Length, "21 bytes, as the 150 handler reads");
        TestAssert.Equal(0u, BitConverter.ToUInt32(bytes, 5), "no target unit");
        var x = BitConverter.ToSingle(bytes, 9);
        TestAssert.True(x > match.Hero.Position.X + 1500, $"the new end is ahead of the axes on their line (x {x:0})");
        var wire = Amberline.Network.Protocol.Patch150Wire.ToClient(3, bytes);
        TestAssert.True(wire is { Length: 21 } && wire[0] == 0xEB, "the 150 client gets it as 0xEB");
        // The 150 client decrypts every packet of eight bytes or more (receive 0x7ae735): sent in clear, the turn was garbage to it and the
        // axes' model flew straight on while the server's came back.
        TestAssert.True(retarget[0].Packet.Encrypt, "the turn leaves encrypted");
        var cipher = match.Runtime.Cipher;
        var sent = retarget[0].Packet.ToWireBytes(cipher, new Amberline.Network.Protocol.Patch150Units());
        TestAssert.True(cipher.Decrypt(sent).AsSpan(0, 21).SequenceEqual(wire), "what the client decrypts is the turn");
        // Whatever its builder asked, a packet of eight bytes or more never leaves in clear for the 150 client.
        var clear = new Amberline.Network.Protocol.PlaintextPacket(3, bytes, encrypt: false, Amberline.Network.Protocol.LeaguePacketReliability.Reliable);
        TestAssert.True(clear.ToWireBytes(cipher, new Amberline.Network.Protocol.Patch150Units()).AsSpan().SequenceEqual(sent), "encrypted by length");
        // Riot sent no 0x57 for axes it had turned (36 of 36): the clients end them at Draven.
        var missile = BitConverter.ToUInt32(bytes, 1);
        match.Advance(4.0);
        TestAssert.Equal(0, own.Packets.Count(entry => entry.Packet.Plaintext.Span[0] == 0x5E && BitConverter.ToUInt32(entry.Packet.Plaintext.Span[1..]) == missile),
            "the returned axes are not destroyed by a packet");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }
    [Check("scripting.authored150-draven-axe-attacks-are-cast-by-hand-and-crit")]
    public static void AxeAttackSpells()
    {
        // The swing with an axe in hand leaves as a cast (0xBE in the 132 numbering) of the attack spell for the hand and the roll: the four
        // spells of the 150 client, the left-hand pair named into the slots of the right-hand pair.
        static bool Holds(ReadOnlySpan<byte> packet, string spell)
        {
            Span<byte> hash = stackalloc byte[4];
            BitConverter.TryWriteBytes(hash, Amberline.Simulation.Spells.SpellSystem.ProtocolHash(spell));
            return packet.IndexOf(hash) >= 0;
        }
        foreach (var (axes, crit, spell) in new[] { (1, false, "DravenSpinningAttack"), (1, true, "DravenSpinningAttackCrit"),
                     (2, false, "DravenSpinningAttack2"), (2, true, "DravenSpinningAttack2Crit") })
        {
            using var match = Arena();
            var foes = Observe(match, match.Foe.Team, match.Foe);
            match.Hero.CritChance = crit ? 1.0 : 0.0;
            for (var i = 0; i < axes; i++)
            {
                match.Hero.SpellCooldowns[0] = 0;
                match.Refill();
                TestAssert.True(match.Cast(0, match.Hero), $"Spinning Axe casts ({i + 1})");
                match.Advance(0.1);
            }
            var since = match.Now;
            match.Hero.HeroAutoAcquire = true;
            for (var i = 0; i < 40 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
            match.Hero.HeroAutoAcquire = false;
            var casts = ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)((dynamic)foes).Packets)
                .Where(entry => entry.At >= since - 0.05 && entry.Packet.Plaintext.Span[0] == 0xBE).Select(entry => entry.Packet.Plaintext.ToArray()).ToList();
            TestAssert.True(casts.Any(packet => Holds(packet, spell)), $"{axes} axe(s), crit {crit}: the swing is cast as {spell} ({casts.Count} casts)");
            foreach (var other in new[] { "DravenSpinningAttack", "DravenSpinningAttackCrit", "DravenSpinningAttack2", "DravenSpinningAttack2Crit" })
                if (other != spell) TestAssert.True(!casts.Any(packet => Holds(packet, other)), $"{axes} axe(s), crit {crit}: no cast of {other}");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
        }
    }

    private static bool HoldsSpell(ReadOnlySpan<byte> packet, string spell)
    {
        Span<byte> hash = stackalloc byte[4];
        BitConverter.TryWriteBytes(hash, Amberline.Simulation.Spells.SpellSystem.ProtocolHash(spell));
        return packet.IndexOf(hash) >= 0;
    }

    private static List<byte[]> PacketsOf(object watcher) =>
        ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)((dynamic)watcher).Packets)
        .Select(entry => entry.Packet.Plaintext.ToArray()).ToList();

    [Check("scripting.authored150-draven-attack-without-an-axe-throws-the-attack-missile")]
    public static void PlainAttackThrowsAttackP()
    {
        // Riot's server (1.0.0.151 replays): a plain attack packet (0x0D or 0x1D here), then, as it leaves, the missile of DravenAttackP_R (base
        // attack), DravenAttackP_L (second attack) or DravenAttackP_RC (critical), with no cast answer (0xBE).
        foreach (var (crit, spells) in new[] { (0.0, new[] { "DravenAttackP_R", "DravenAttackP_L" }), (1.0, new[] { "DravenAttackP_RC" }) })
        {
            using var match = Arena();
            var foes = Observe(match, match.Foe.Team, match.Foe);
            match.Hero.CritChance = crit;
            match.Hero.HeroAutoAcquire = true;
            match.Hero.AttackTarget = match.Foe.NetId;
            for (var i = 0; i < 60 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
            match.Hero.HeroAutoAcquire = false;
            match.Hero.AttackTarget = null;
            var packets = PacketsOf(foes);
            TestAssert.True(packets.Any(packet => packet[0] is 0x0D or 0x1D), $"crit {crit}: a plain attack packet");
            TestAssert.True(packets.Any(packet => packet[0] == 0x41 && spells.Any(spell => HoldsSpell(packet, spell))),
                $"crit {crit}: the missile of {string.Join(" or ", spells)}");
            TestAssert.True(!packets.Any(packet => packet[0] == 0xBE), $"crit {crit}: no cast answer");
            TestAssert.True(HitsOn(match, "Foe").Count >= 1, "the swing lands");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
        }
    }

    [Check("scripting.authored150-draven-an-axe-caught-in-the-windup-is-thrown-and-spent-at-once")]
    public static void AxeOfTheWindup()
    {
        // Riot's server: an attack that began without an axe and finds one as it leaves is DravenAttackP_RQ, and the axe is spent there, before the hit.
        using var match = Arena();
        var foes = Observe(match, match.Foe.Team, match.Foe);
        match.Hero.CritChance = 0.0;
        match.Hero.HeroAutoAcquire = true;
        match.Hero.AttackTarget = match.Foe.NetId;
        for (var i = 0; i < 90 && !PacketsOf(foes).Any(packet => packet[0] is 0x0D or 0x1D); i++) match.Advance(1.0 / 30.0);
        TestAssert.True(match.Cast(0, match.Hero), "Spinning Axe casts");
        TestAssert.Equal(1, match.Hero.Buffs.Count(buff => buff.Name == "DravenSpinningAttack"), "one axe in hand in the windup");
        for (var i = 0; i < 30 && !PacketsOf(foes).Any(packet => packet[0] == 0x41 && HoldsSpell(packet, "DravenAttackP_RQ")); i++) match.Advance(1.0 / 30.0);
        TestAssert.True(PacketsOf(foes).Any(packet => packet[0] == 0x41 && HoldsSpell(packet, "DravenAttackP_RQ")), "the axe is thrown");
        TestAssert.Equal(0, HitsOn(match, "Foe").Count, "it has not landed yet");
        TestAssert.Equal(0, match.Hero.Buffs.Count(buff => buff.Name == "DravenSpinningAttack"), "the axe is spent as it leaves");
        for (var i = 0; i < 30 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(1.0 / 30.0);
        TestAssert.True(match.Foe.Buffs.Any(buff => buff.Name == "DravenDot"), "and the hit is an axe's");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }

    [Check("scripting.authored150-draven-an-axe-is-caught-as-it-lands-or-lost")]
    public static void AxeIsCaughtAsItLandsOrLost()
    {
        // Riot's traffic: every catch at the landing (1.2 s after the hit), from up to 145 away. A late arrival finds nothing.
        foreach (var (away, late, caught) in new[] { (140.0, false, true), (150.0, false, false), (400.0, true, false) })
        {
            using var match = Arena();
            TestAssert.True(match.Cast(0, match.Hero), "Spinning Axe casts");
            match.Advance(0.1);
            match.Hero.HeroAutoAcquire = true;
            for (var i = 0; i < 40 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
            match.Hero.HeroAutoAcquire = false;
            match.Hero.Target = null;
            match.Foe.Position = new Position2(9000, 7000);
            match.Advance(0.05);
            var axe = match.Module.Buffs!.Find(match.Hero, "DravenSpinningReturnCatch")!;
            var land = (Amberline.Scripting.BuildingBlocks.Runtime.BbTable)(axe.Stacks.Count > 0 ? axe.Stacks[^1].Vars : axe.InstanceVars)["LandPos"]!;
            var point = new Position2(Convert.ToDouble(land["x"]), Convert.ToDouble(land["z"]));
            match.Hero.Position = point + new Position2(0, away);
            match.Advance(1.3);
            if (late) { match.Hero.Position = point; match.Advance(0.6); }
            TestAssert.Equal(caught, Buff(match.Hero, "DravenSpinningAttack") is not null, $"{away} from the axe, late {late}, at {match.Hero.Position}, axe {point}");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
        }
    }

    [Check("scripting.authored150-draven-one-attack-spends-one-axe-of-two")]
    public static void OneAxePerAttack()
    {
        // 0.1.17: with two axes in hand one attack threw both (two returns, 270 % damage). Riot's traffic shows one return per attack.
        using var match = Arena();
        for (var i = 0; i < 2; i++)
        {
            match.Hero.SpellCooldowns[0] = 0;
            match.Refill();
            TestAssert.True(match.Cast(0, match.Hero), $"Spinning Axe casts ({i + 1})");
            match.Advance(0.1);
        }
        TestAssert.Equal(2, Buff(match.Hero, "DravenSpinningAttack")?.Stacks ?? 0, "two axes in hand");
        match.Hero.CritChance = 0.0;
        var ad = match.Hero.AttackDamage;
        match.Hero.HeroAutoAcquire = true;
        for (var i = 0; i < 40 && HitsOn(match, "Foe").Count == 0; i++) match.Advance(0.05);
        match.Hero.HeroAutoAcquire = false;
        match.Hero.Target = null;
        match.Foe.Position = new Position2(9000, 7000);
        match.Advance(0.05);
        TestAssert.Near(ad * 1.85, HitsOn(match, "Foe").First().Raw, 2.0, $"one axe's bonus, 185% at rank 5 ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Equal(1, Buff(match.Hero, "DravenSpinningAttack")?.Stacks ?? 0, "one axe stays in hand");
        TestAssert.Equal(1, match.Hero.Buffs.Count(buff => buff.Name == "DravenSpinningReturnCatch"), "one axe in the air");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }
}
