using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Varus as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // The charged-cast update as the 1.0.0.150 client sends it (opcode 0xE3, net id 0), through the session's 150 wire.
    private static void Charge150(Match match, int seat, int slot, Position2 aim, bool released)
    {
        var packet = ChargePackets.Build(slot, released, (float)aim.X, 0f, (float)aim.Z);
        packet[0] = ChargePackets.ClientOpcode150;
        match.Runtime.Session.ClientWire150 = true;
        try { match.Runtime.Session.Receive(seat + 1, 1, match.Runtime.Cipher.Encrypt(packet), match.Runtime.Dependencies.Gameplay); }
        finally { match.Runtime.Session.ClientWire150 = false; }
        match.Runtime.Delivery.Flush();
    }

    private static int Stacks150(Entity unit, string name) =>
        unit.Buffs.Where(b => string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase)).Sum(b => b.Stacks);

    // Piercing Arrow's damage at rank 1 for a charge between 0 and 1 (VarusQ.lua).
    private static double VarusQDamage(Entity varus, double charge)
    {
        var low = RawEffect150("VarusQ", 1, 1);
        var high = RawEffect150("VarusQ", 2, 1);
        return low + (high - low) * charge + varus.AttackDamage * GameData.Default.Spell("VarusQ").Coefficient * (1.0 + 0.65 * charge);
    }

    [Check("scripting.authored150-varus-tooltips-show-the-arrow-and-hail-damage")]
    public static void VarusTooltips150()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        match.Runtime.Tick(0.5);
        var q = varus.ScriptSpellTooltips[0];
        TestAssert.Near(varus.AttackDamage * GameData.Default.Spell("VarusQ").Coefficient, q[0], 1.0, $"Piercing Arrow (+@f1@) = total attack damage x Coefficient ({q[0]:0.00})");
        TestAssert.Near(q[0] * 1.65, q[1], 1e-3, "(+@f2@) = 1.65 times that (Riot's series)");
        TestAssert.True(varus.ScriptSpellTooltips[2][0] >= 0, "Hail of Arrows @f1@ is written");
    }

    [Check("scripting.authored150-varus-q-charges-and-fires-on-the-150-release-packet")]
    public static void VarusQRelease()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        // Beyond the uncharged range (925), within the full one.
        annie.Position = new Position2(varus.Position.X + 1300.0, varus.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, varus, 0, annie.Position), "Piercing Arrow starts charging");
        var early = Drops150(match, annie, 1.4);
        TestAssert.Equal(0, early.Count, "nothing flies before the release");
        TestAssert.True(HasBuff150(varus, "VarusQ"), "charging");
        Charge150(match, 0, 0, annie.Position, released: true);
        var drops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, drops.Count, "one arrow: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(VarusQDamage(varus, 1.0), annie.Armor), drops[0].Damage, 2.0, "full charge damage");
        TestAssert.False(HasBuff150(varus, "VarusQ"), "the charge ended");
    }

    [Check("scripting.authored150-varus-q-partial-charge-and-aim-from-the-update")]
    public static void VarusQPartial()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X, varus.Position.Z + 600.0);
        RealHealth150(match, annie);
        // Cast toward +x, then the aim update turns it toward Annie (+z) before the release.
        TestAssert.True(Cast150(match, varus, 0, new Position2(varus.Position.X + 600.0, varus.Position.Z)), "cast");
        var start = match.Runtime.Spells.CurrentTime;
        Drops150(match, annie, 0.5);
        Charge150(match, 0, 0, annie.Position, released: false);
        Drops150(match, annie, 0.1);
        var held = match.Runtime.Spells.CurrentTime - start;
        Charge150(match, 0, 0, annie.Position, released: true);
        var drops = Drops150(match, annie, 1.0);
        TestAssert.Equal(1, drops.Count, "the arrow follows the aim: " + string.Join(", ", drops));
        var charge = Math.Min(1.0, held / 1.25);
        TestAssert.Near(Mitigated150(VarusQDamage(varus, charge), annie.Armor), drops[0].Damage,
            Mitigated150(VarusQDamage(varus, 0.1) - VarusQDamage(varus, 0.0), annie.Armor), $"damage for a {charge:0.00} charge");
    }

    [Check("scripting.authored150-varus-q-fails-after-the-hold-and-refunds-half-the-mana")]
    public static void VarusQTimeout()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 800.0, varus.Position.Z);
        RealHealth150(match, annie);
        var mana = varus.Mana;
        TestAssert.True(Cast150(match, varus, 0, annie.Position), "cast");
        match.Runtime.Tick(0.3);
        TestAssert.True(varus.Mana < mana - 1.0, "the cast costs mana");
        var spent = varus.Mana;
        var drops = Drops150(match, annie, RawEffect150("VarusQ", 5, 1) + 1.0);
        TestAssert.Equal(0, drops.Count, "no arrow: " + string.Join(", ", drops));
        TestAssert.False(HasBuff150(varus, "VarusQ"), "the charge is over");
        var cost = mana - spent;
        TestAssert.True(varus.Mana - spent >= cost * RawEffect150("VarusQ", 4, 1) * 0.01 - 0.5, $"half the mana back: {varus.Mana - spent:0.0} of {cost:0.0}");
    }

    [Check("scripting.authored150-varus-q-slows-varus-while-charging")]
    public static void VarusQSlow()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        match.Runtime.HeroStats.Refresh(varus);
        var speed = varus.Speed;
        TestAssert.True(Cast150(match, varus, 0, new Position2(varus.Position.X + 600.0, varus.Position.Z)), "cast");
        match.Runtime.Tick(0.5);
        match.Runtime.HeroStats.Refresh(varus);
        TestAssert.Near(speed * 0.8, varus.Speed, 1.0, "20 % slower");
    }

    [Check("scripting.authored150-varus-w-blight-stacks-and-e-detonates-it")]
    public static void VarusBlight()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 300.0, varus.Position.Z);
        RealHealth150(match, annie);
        match.Attack(0, annie);
        for (var i = 0; i < 300 && Stacks150(annie, "VarusWDebuff") < 3; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.Equal(3, Stacks150(annie, "VarusWDebuff"), "three Blight stacks at most");
        // Step back so the attacks stop, then throw the volley at her.
        match.Move(0, new Position2(varus.Position.X - 300.0, varus.Position.Z));
        match.Runtime.Tick(1.0);
        TestAssert.Equal(3, Stacks150(annie, "VarusWDebuff"), "the stacks last");
        var before = annie.Health;
        TestAssert.True(Cast150(match, varus, 2, annie.Position), "Hail of Arrows");
        var drops = Drops150(match, annie, 1.6);
        // No item: no bonus attack damage, so the volley is its base amount.
        var e = Mitigated150(RawEffect150("VarusE", 1, 1), annie.Armor);
        var blight = Mitigated150(3 * (RawEffect150("VarusW", 2, 1) + Ap150(varus, "VarusW", "Coefficient2")) * 0.01 * annie.MaxHealth, annie.SpellBlock);
        TestAssert.Near(e + blight, before - annie.Health, 3.0, $"the volley ({e:0.0}) and the Blight ({blight:0.0}): " + string.Join(", ", drops));
        TestAssert.Equal(0, Stacks150(annie, "VarusWDebuff"), "the stacks are spent");
        TestAssert.True(HasBuff150(annie, "GrievousWound"), "healing cut on the corrupted ground");
        TestAssert.True(HasBuff150(annie, "Slow"), "slowed");
    }

    /// <summary>The blasts reach as far as Riot's did in the replays, further than the aiming circle of their records (235, 180, 220).</summary>
    [Check("scripting.authored150-varus-syndra-zyra-blasts-reach-past-their-aiming-circle")]
    public static void BlastRadii()
    {
        foreach (var (champion, slot, radius) in new[] { ("Varus", 2, 300.0), ("Syndra", 0, 210.0), ("Zyra", 0, 260.0) })
            foreach (var (gap, hit) in new[] { (radius - 8.0, true), (radius + 8.0, false) })
            {
                using var match = new Match(champion, Team.Order, enemyChampion: "Annie");
                var caster = match.Hero(0);
                var annie = match.Hero(1);
                var center = new Position2(caster.Position.X + 400.0, caster.Position.Z);
                annie.Position = new Position2(center.X, center.Z + gap);
                RealHealth150(match, annie);
                TestAssert.True(Cast150(match, caster, slot, center), champion + " casts");
                TestAssert.Equal(hit, Drops150(match, annie, 1.6).Count > 0, $"{champion}: a hero {gap:0} from the centre is " + (hit ? "hit" : "missed"));
            }
    }

    [Check("scripting.authored150-varus-r-roots-and-spreads-to-a-nearby-champion")]
    public static void VarusR()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie", extraEnemy: true);
        var varus = match.Hero(0);
        var first = match.Hero(1);
        var second = match.Hero(2);
        first.Position = new Position2(varus.Position.X + 600.0, varus.Position.Z);
        second.Position = new Position2(varus.Position.X + 600.0, varus.Position.Z + 400.0);
        RealHealth150(match, first);
        RealHealth150(match, second);
        var before = first.Health;
        TestAssert.True(Cast150(match, varus, 3, first.Position), "Chain of Corruption");
        var rooted = false;
        for (var i = 0; i < 60 && !rooted; i++) { match.Runtime.Tick(1.0 / 30.0); rooted = HasBuff150(first, "VarusRRoot"); }
        TestAssert.True(rooted, "the first champion is rooted");
        TestAssert.Near(Mitigated150(RawEffect150("VarusR", 1, 1) + Ap150(varus, "VarusR"), first.SpellBlock), before - first.Health, 2.0, "the tendril's damage");
        var spread = false;
        for (var i = 0; i < 45 && !spread; i++) { match.Runtime.Tick(1.0 / 30.0); spread = HasBuff150(second, "VarusRRoot"); }
        TestAssert.False(spread, "the tether needs 2 s before the corruption spreads");
        TestAssert.True(HasBuff150(second, "VarusRSecondary") && HasBuff150(second, "VarusRTooltip"), "the second carries the tendril and its icon");
        for (var i = 0; i < 45 && !spread; i++) { match.Runtime.Tick(1.0 / 30.0); spread = HasBuff150(second, "VarusRRoot"); }
        TestAssert.True(spread, "the corruption spreads to the second");
        TestAssert.True(second.Health < second.MaxHealth - 50.0, "and hurts it");
    }

    [Check("scripting.authored150-varus-passive-a-champion-kill-gives-attack-speed")]
    public static void VarusPassive()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 300.0, varus.Position.Z);
        RealHealth150(match, annie);
        annie.Health = 1.0;
        match.Attack(0, annie);
        for (var i = 0; i < 90 && annie.Alive; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.False(annie.Alive, "Annie dies");
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(varus, "VarusPassiveBuffDisplay"), "Living Vengeance: " + string.Join(",", varus.Buffs.Select(b => b.Name)));
    }

    [Check("scripting.authored150-varus-q-an-aim-update-alone-starts-the-charge")]
    public static void VarusQStartedByAim()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 800.0, varus.Position.Z);
        RealHealth150(match, annie);
        // No cast request: the client's first aim update starts the charge, later ones only aim.
        Charge150(match, 0, 0, annie.Position, released: false);
        match.Runtime.Tick(0.4);
        Charge150(match, 0, 0, annie.Position, released: false);
        TestAssert.True(HasBuff150(varus, "VarusQ"), "charging");
        Drops150(match, annie, 1.0);
        Charge150(match, 0, 0, annie.Position, released: true);
        var drops = Drops150(match, annie, 1.0);
        TestAssert.Equal(1, drops.Count, "one arrow: " + string.Join(", ", drops));
        TestAssert.False(HasBuff150(varus, "VarusQ"), "over");
    }

    // owner, 0.1.17: "le Q de Varus reste bloqué parfois même après relâchement". A key let go within the cast's windup sends its release
    // before the charge buff exists; the press, not the cast, clears an earlier release (SpellSystem.NoteChargePress), so it still fires.
    [Check("scripting.authored150-varus-q-a-release-during-the-windup-still-fires")]
    public static void VarusQEarlyRelease()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 700.0, varus.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, varus, 0, annie.Position), "press");
        TestAssert.False(HasBuff150(varus, "VarusQ"), "the charge has not started yet (windup)");
        Charge150(match, 0, 0, annie.Position, released: true);
        var drops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, drops.Count, "the early release fires the arrow: " + string.Join(", ", drops));
        TestAssert.False(HasBuff150(varus, "VarusQ"), "the bow is not left drawn");
        // The next press starts a fresh charge: the old release does not fire it at once.
        varus.SpellCooldowns[0] = 0;
        varus.Mana = varus.MaxMana;
        TestAssert.True(Cast150(match, varus, 0, annie.Position), "second press");
        Drops150(match, annie, 0.6);
        TestAssert.True(HasBuff150(varus, "VarusQ"), "the second charge holds until its own release");
    }

    // owner, 20 December 2026: "Piercing arrow reste lock après l'utilisation" (the bow stays drawn and the cast bar up after the shot).
    // Riot's 1.0.0.151 servers sent VarusQ's cast answer a second time at the release, flagged isEndCharge (@9 bit 0 on the 150 wire), with
    // the charge's own cast info: the client ends the charge only on it (SpellPackets.CastSpellAnswerEndCharge).
    [Check("scripting.authored150-varus-q-release-sends-the-end-of-charge-cast-answer")]
    public static void VarusQEndChargeAnswer()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 700.0, varus.Position.Z);
        RealHealth150(match, annie);
        match.Clear();
        TestAssert.True(Cast150(match, varus, 0, annie.Position), "press");
        Drops150(match, annie, 0.8);
        var own = match.Captures[0].Packets;
        TestAssert.Equal(0, own.Count(packet => packet.Plaintext.Span[0] == SpellPackets.EndChargeCastAnswerOpcode), "no end of charge while the bow is drawn");
        var press = own.Where(packet => packet.Plaintext.Span[0] == SpellPackets.CastSpellAnswerOpcode &&
            BitConverter.ToUInt32(packet.Plaintext.Span[(9 + 2)..]) == ProtocolEncoding.HashString("VarusQ")).ToList();
        TestAssert.Equal(1, press.Count, "one cast answer for the press");
        var aim = new Position2(varus.Position.X + 500.0, varus.Position.Z + 300.0);
        Charge150(match, 0, 0, aim, released: true);
        Drops150(match, annie, 0.5);
        var ends = own.Where(packet => packet.Plaintext.Span[0] == SpellPackets.EndChargeCastAnswerOpcode).ToList();
        TestAssert.Equal(1, ends.Count, "one end-of-charge answer at the release");
        TestAssert.False(HasBuff150(varus, "VarusQ"), "the charge ended");
        var first = press[0].Plaintext.ToArray();
        var end = ends[0].Plaintext.ToArray();
        TestAssert.Equal(first.Length, end.Length, "same cast info size");
        // Same caster, sync id, spell, cast net id, level, missile; TargetPosition (cast info @0x17) is the release aim; TargetPositionEnd
        // and the times are the press's; LaunchPosition (the last 12 bytes) is where Varus stands.
        TestAssert.True(first.AsSpan(1, 9 + 0x17 - 1).SequenceEqual(end.AsSpan(1, 9 + 0x17 - 1)), "the press's cast header");
        TestAssert.Near(aim.X, BitConverter.ToSingle(end, 9 + 0x17), 0.5, "aim x");
        TestAssert.Near(aim.Z, BitConverter.ToSingle(end, 9 + 0x17 + 8), 0.5, "aim z");
        TestAssert.True(first.AsSpan(9 + 0x23, first.Length - 12 - (9 + 0x23)).SequenceEqual(end.AsSpan(9 + 0x23, end.Length - 12 - (9 + 0x23))),
            "the rest of the press's cast info");
        TestAssert.Near(varus.Position.X, BitConverter.ToSingle(end, end.Length - 12), 0.5, "launch x");
        // On the 150 wire: CastSpellAns 0xB2 with isEndCharge set, as Riot's.
        var wire = Patch150Wire.ToClient(ends[0].Channel, ends[0].Plaintext.Span)!;
        TestAssert.Equal(0xB2, (int)wire[0], "150 CastSpellAns");
        TestAssert.Equal(1, (int)wire[9], "isEndCharge");
        TestAssert.Equal(end.Length + 1, wire.Length, "the flag byte inserted");
        var pressWire = Patch150Wire.ToClient(press[0].Channel, press[0].Plaintext.Span)!;
        TestAssert.Equal(0, (int)pressWire[9], "the press's answer is not an end of charge");
    }
}
