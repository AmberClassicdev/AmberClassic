using Amberline.Core;
using Amberline.Core.Buffs;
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

    /// <summary>
    /// Hail of Arrows hurts when it lands. Riot's replays (none of Varus in 1.0.0.150; 1.0.0.151 and 152, 257 volleys whose damage was seen): the damage left
    /// with the landing effect VarusEAOE, never after it, 0.745 s (median) after the cast answer (1.0.0.146 and 147 the same, 27 volleys). Here the
    /// volley lands 0.80 s after the answer: a missile a script launches leaves on the step after the cast frame, for every champion.
    /// </summary>
    [Check("scripting.authored150-varus-e-hurts-on-the-step-its-volley-lands")]
    public static void VarusEDamageAtTheLanding()
    {
        const double step = 1.0 / 30.0;
        var failures = new List<string>();
        // The cast moves against the units' 0.25 s update pass, one step at a time.
        for (var phase = 0; phase < 8; phase++)
        {
            using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
            var varus = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(varus.Position.X + 500.0, varus.Position.Z);
            RealHealth150(match, annie);
            for (var i = 0; i < phase; i++) match.Runtime.Tick(step);
            var start = match.Runtime.Spells.CurrentTime;
            TestAssert.True(Cast150(match, varus, 2, annie.Position), "Hail of Arrows");
            double? landed = null, hurt = null;
            var health = annie.Health;
            for (var i = 0; i < 45 && hurt is null; i++)
            {
                match.Runtime.Tick(step);
                var at = match.Runtime.Spells.CurrentTime - start;
                if (landed is null && match.Runtime.World.Entities.Values.Any(unit => HasBuff150(unit, "VarusEMissile"))) landed = at;
                if (annie.Health < health - 1.0) hurt = at;
            }
            if (landed is null || hurt is null || Math.Abs(hurt.Value - landed.Value) > 1e-6 || landed.Value is < 0.7 or > 0.84)
                failures.Add($"phase {phase}: landed {landed:0.000}, hurt {hurt:0.000}");
        }
        TestAssert.True(failures.Count == 0, string.Join("; ", failures));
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
        TestAssert.True(HasBuff150(second, "VarusRSecondary"), "the tendril leaves for the second on the step the root lands (Riot's replays, 83 of 83)");
        TestAssert.Near(Mitigated150(RawEffect150("VarusR", 1, 1) + Ap150(varus, "VarusR"), first.SpellBlock), before - first.Health, 2.0, "the tendril's damage");
        var spread = false;
        for (var i = 0; i < 45 && !spread; i++) { match.Runtime.Tick(1.0 / 30.0); spread = HasBuff150(second, "VarusRRoot"); }
        TestAssert.False(spread, "the tether needs 2 s before the corruption spreads");
        TestAssert.True(HasBuff150(second, "VarusRSecondary") && HasBuff150(second, "VarusRTooltip"), "the second carries the tendril and its icon");
        for (var i = 0; i < 45 && !spread; i++) { match.Runtime.Tick(1.0 / 30.0); spread = HasBuff150(second, "VarusRRoot"); }
        TestAssert.True(spread, "the corruption spreads to the second");
        TestAssert.True(second.Health < second.MaxHealth - 50.0, "and hurts it");
    }

    /// <summary>
    /// Two champions who stay side by side are each struck once by one cast. A 3 s mark let the corruption go back and forth between them with no
    /// end, each 2 s tendril reaching a champion whose mark had just run out.
    /// </summary>
    [Check("scripting.authored150-varus-r-strikes-a-champion-once-per-cast")]
    public static void VarusRStrikesOncePerCast()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie", extraEnemy: true);
        var varus = match.Hero(0);
        Entity[] enemies = [match.Hero(1), match.Hero(2)];
        enemies[0].Position = new Position2(varus.Position.X + 600.0, varus.Position.Z);
        enemies[1].Position = new Position2(varus.Position.X + 600.0, varus.Position.Z + 400.0);
        foreach (var enemy in enemies) RealHealth150(match, enemy);
        TestAssert.True(Cast150(match, varus, 3, enemies[0].Position), "Chain of Corruption");
        var roots = new int[2];
        var held = new bool[2];
        var tendrils = 0;
        for (var i = 0; i < 20 * 30; i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            for (var n = 0; n < 2; n++)
            {
                enemies[n].Health = enemies[n].MaxHealth;
                var now = HasBuff150(enemies[n], "VarusRRoot");
                if (now && !held[n]) roots[n]++;
                held[n] = now;
                if (i > 5 * 30 && HasBuff150(enemies[n], "VarusRSecondary")) tendrils++;
            }
        }
        TestAssert.Equal("1,1", string.Join(",", roots), "one root each in the 20 s after the cast");
        TestAssert.Equal(0, tendrils, "no tendril leaves for a champion already struck");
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

    // The project owner, 0.1.17: "le Q de Varus reste bloqué parfois même après relâchement". A key let go within the cast's windup sends its release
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

    // The project owner, 22 December 2026 (0.1.28, Twisted Treeline): the bow stays drawn. A press of Q inside another spell's windup is held until that
    // spell's cast frame and handled a second time then; a key let go in between had its release cleared by that second handling.
    [Check("scripting.authored150-varus-q-pressed-and-released-inside-another-windup-still-fires")]
    public static void VarusQReleasedWhileHeld()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 700.0, varus.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Press150(match, 0, 2, new Position2(varus.Position.X, varus.Position.Z + 600.0)), "Hail of Arrows");
        match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(Press150(match, 0, 0, annie.Position), "Q pressed inside its windup is held");
        match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(varus.SpellCooldowns[0] <= 0.0, "Q has not been cast yet");
        Charge150(match, 0, 0, annie.Position, released: true);
        var drops = Drops150(match, annie, 2.0);
        TestAssert.False(HasBuff150(varus, "VarusQ"), "the bow is not left drawn");
        TestAssert.Equal(1, drops.Count, "the arrow flies: " + string.Join(", ", drops));
        // The release belongs to that press only: the next one charges until its own.
        varus.SpellCooldowns[0] = 0;
        varus.Mana = varus.MaxMana;
        TestAssert.True(Press150(match, 0, 0, annie.Position), "second press");
        Drops150(match, annie, 0.6);
        TestAssert.True(HasBuff150(varus, "VarusQ"), "the second charge holds until its own release");
    }

    // The project owner, 22 December 2026 (0.1.28): the bow stays drawn. The 1.0.0.150 client watches its active cast while a charge runs (0x837e20): once
    // another cast, an attack included, takes that place it drops the charge without sending the key's release (11 of 25 charges of that match sent
    // none). Riot's Varus never attacked while he held the bow: 0 attack packets in 408 charges against 4467 outside them (1.0.0.151 and 152).
    [Check("scripting.authored150-varus-q-no-attack-starts-while-the-bow-is-drawn")]
    public static void VarusQNoAttack()
    {
        var failures = new List<string>();
        foreach (var ordered in new[] { "before", "during" })
        {
            using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
            var varus = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(varus.Position.X + 400.0, varus.Position.Z);
            RealHealth150(match, annie);
            int Attacks() => match.Captures[0].Packets.Count(packet => packet.Plaintext.Span[0] is 0x0D or 0x1D &&
                BitConverter.ToUInt32(packet.Plaintext.Span[1..]) == varus.NetId);
            if (ordered == "before") { Attack150(match, 0, annie); match.Runtime.Tick(1.0); }
            match.Clear();
            TestAssert.True(Press150(match, 0, 0, annie.Position), "press");
            for (var i = 0; i < 30 && !HasBuff150(varus, "VarusQ"); i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.True(HasBuff150(varus, "VarusQ"), "charging");
            match.Clear();
            if (ordered == "during") Attack150(match, 0, annie);
            for (var i = 0; i < 75; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.True(HasBuff150(varus, "VarusQ"), "still charging");
            if (Attacks() != 0) failures.Add($"attack ordered {ordered} the charge: {Attacks()} attacks while the bow is drawn");
            Charge150(match, 0, 0, annie.Position, released: true);
            for (var i = 0; i < 10; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.False(HasBuff150(varus, "VarusQ"), "released");
            match.Clear();
            Attack150(match, 0, annie);
            for (var i = 0; i < 60; i++) match.Runtime.Tick(1.0 / 30.0);
            if (Attacks() == 0) failures.Add($"attack ordered {ordered} the charge: no attack after the shot");
        }
        TestAssert.True(failures.Count == 0, string.Join("; ", failures));
    }

    // Riot's Varus cast no other spell while he held the bow (408 charges, 1.0.0.151 and 152), and a cast answer inside a charge loses the release too.
    [Check("scripting.authored150-varus-q-no-other-spell-while-the-bow-is-drawn")]
    public static void VarusQNoOtherSpell()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(varus.Position.X + 700.0, varus.Position.Z);
        RealHealth150(match, annie);
        int Answers() => match.Captures[0].Packets.Count(packet => packet.Plaintext.Span[0] == SpellPackets.CastSpellAnswerOpcode &&
            BitConverter.ToUInt32(packet.Plaintext.Span[1..]) == varus.NetId);
        TestAssert.True(Press150(match, 0, 0, annie.Position), "press");
        // One press inside the bow's own windup, one once it is drawn.
        Press150(match, 0, 2, annie.Position);
        for (var i = 0; i < 30 && !HasBuff150(varus, "VarusQ"); i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(HasBuff150(varus, "VarusQ"), "charging");
        match.Clear();
        for (var i = 0; i < 15; i++) match.Runtime.Tick(1.0 / 30.0);
        Press150(match, 0, 2, annie.Position);
        for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.Equal(0, Answers(), "no other spell is answered while the bow is drawn");
        TestAssert.True(varus.SpellCooldowns[2] <= 0.0, "Hail of Arrows is not spent");
        Charge150(match, 0, 0, annie.Position, released: true);
        for (var i = 0; i < 20; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.False(HasBuff150(varus, "VarusQ"), "released");
        TestAssert.True(Press150(match, 0, 2, annie.Position), "Hail of Arrows casts again after the shot");
        for (var i = 0; i < 10; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(varus.SpellCooldowns[2] > 0.0, "and is spent");
    }

    // Riot's servers ended the charge in the frame of a silence, a taunt or a stun on Varus and when the hold ran out (1.0.0.151 and 152 replays): VarusQExpire,
    // half the mana back and the unit's stop, on which the client lets go of the bow. A slow leaves the charge running.
    [Check("scripting.authored150-varus-q-a-control-or-the-end-of-the-hold-stops-the-charge")]
    public static void VarusQInterrupted()
    {
        var failures = new List<string>();
        foreach (var type in new BuffType?[] { BuffType.Stun, BuffType.Silence, BuffType.Taunt, BuffType.Slow, null })
        {
            using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
            var varus = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(varus.Position.X + 2500.0, varus.Position.Z);
            var full = varus.Mana;
            TestAssert.True(Press150(match, 0, 0, annie.Position), "press");
            for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.True(HasBuff150(varus, "VarusQ"), "charging");
            var spent = varus.Mana;
            match.Clear();
            if (type is { } control) match.Runtime.Buffs.AddBuff(varus, control.ToString(), control, 1.0, annie.NetId);
            for (var i = 0; i < (type is null ? 120 : 6); i++) match.Runtime.Tick(1.0 / 30.0);
            var over = !HasBuff150(varus, "VarusQ");
            var stops = match.Captures[0].Packets.Count(packet => packet.Plaintext.Span[0] == 0x39 && BitConverter.ToUInt32(packet.Plaintext.Span[1..]) == varus.NetId);
            var back = varus.Mana - spent;
            var cost = full - spent;
            var ends = type is not BuffType.Slow;
            if (over != ends || (stops > 0) != ends || (back > cost * 0.4) != ends)
                failures.Add($"{type?.ToString() ?? "hold"}: over {over}, stops {stops}, mana back {back:0.0} of {cost:0.0}");
        }
        TestAssert.True(failures.Count == 0, string.Join("; ", failures));
    }

    // The cast request a client sends (0xA3), through the session's dispatcher, which holds a press inside a windup.
    private static bool Press150(Match match, int seat, int slot, Position2 at)
    {
        var payload = new byte[34];
        payload[0] = 0xA3;
        BitConverter.TryWriteBytes(payload.AsSpan(1), match.Hero(seat).NetId);
        payload[5] = (byte)(slot << 1);
        foreach (var offset in new[] { 6, 18 })
        {
            BitConverter.TryWriteBytes(payload.AsSpan(offset), (float)at.X);
            BitConverter.TryWriteBytes(payload.AsSpan(offset + 8), (float)at.Z);
        }
        return match.Runtime.Session.DispatchGameplay(seat + 1, 1, payload, match.Runtime.Dependencies.Gameplay);
    }

    // The project owner, 20 December 2026: "Piercing arrow reste lock après l'utilisation" (the bow stays drawn and the cast bar up after the shot).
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

    // His Run clip as the client is told it, and a haste (or the hero's own speed at 0) that brings him to a movement speed.
    private static string? RunClip150(Entity hero) => hero.ScriptAnimationOverrides.GetValueOrDefault("run");

    private static void RunAt150(Match match, Entity hero, double speed)
    {
        if (hero.Buffs.FirstOrDefault(b => b.Name == "ProbeHaste") is { } old) match.Runtime.Buffs.RemoveBuff(hero, old.Slot);
        match.Runtime.Tick(0.1);
        var raw = speed > 415.0 ? 415.0 + (speed - 415.0) / 0.8 : speed; // the game keeps 80 % of what passes 415
        if (raw > hero.Speed)
            match.Runtime.Buffs.AddBuff(hero, "ProbeHaste", BuffType.Haste, 60.0, hero.NetId, new BuffPayload { MoveSpeedPercent = raw / hero.Speed - 1.0 });
        match.Runtime.Tick(0.6);
        if (speed > 0.0) TestAssert.Near(speed, hero.Speed, 0.1, "the haste");
    }

    // Riot's 1.0.0.151 replays (Varus as in 1.0.0.150): "run" from the start, run2 at 380 movement speed and more ("run" at 369.36), Spell1_Walk and
    // Spell1_Idle in place of his run and his idle for the length of a charge, then the clip of his speed again.
    [Check("scripting.authored150-varus-run-clip-follows-his-speed")]
    public static void VarusRun()
    {
        foreach (var skin in new[] { 0, 1 })
        {
            using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
            var varus = match.Hero(0);
            varus.SkinId = skin;
            match.Hero(1).Position = new Position2(varus.Position.X + 3000.0, varus.Position.Z);
            match.Runtime.Tick(0.6);
            TestAssert.Equal("run", RunClip150(varus), $"skin {skin}: at {varus.Speed}");
            RunAt150(match, varus, 369.3);
            TestAssert.Equal("run", RunClip150(varus), $"skin {skin}: at 369.3");
            RunAt150(match, varus, 380.0);
            TestAssert.Equal("run2", RunClip150(varus), $"skin {skin}: at 380");
            match.Clear();
            match.Runtime.Tick(2.0);
            TestAssert.False(string.Join("\n", Steps150(match, 0.5)).Contains("SetAnimStates"), $"skin {skin}: sent once, not on every pass");
            foreach (var fast in new[] { true, false })
            {
                if (!fast) RunAt150(match, varus, 0.0);
                varus.SpellCooldowns[0] = 0.0;
                var aim = new Position2(varus.Position.X + 900.0, varus.Position.Z);
                TestAssert.True(Cast150(match, varus, 0, aim), "Piercing Arrow is drawn");
                match.Runtime.Tick(1.0);
                TestAssert.True(HasBuff150(varus, "VarusQ"), "charging");
                TestAssert.Equal("Spell1_Walk", RunClip150(varus), $"skin {skin}, fast {fast}: the walk of the charge");
                TestAssert.Equal("Spell1_Idle", varus.ScriptAnimationOverrides.GetValueOrDefault("idle1"), $"skin {skin}: the idle of the charge");
                Charge150(match, 0, 0, aim, released: true);
                match.Runtime.Tick(0.6);
                TestAssert.False(HasBuff150(varus, "VarusQ"), "the arrow is gone");
                TestAssert.Equal(fast ? "run2" : "run", RunClip150(varus), $"skin {skin}, fast {fast}: the clip of his speed again ({varus.Speed})");
                TestAssert.False(varus.ScriptAnimationOverrides.Keys.Any(key => key.StartsWith("idle", StringComparison.Ordinal)), $"skin {skin}: his own idle again");
            }
            // The stub says PersistsThroughDeath: still followed after a death.
            varus.Alive = false;
            varus.Health = 0.0;
            match.Runtime.Combat.ScheduleRespawn(varus);
            for (var t = 0; t < 90 && !varus.Alive; t++) match.Runtime.Tick(1.0);
            TestAssert.True(varus.Alive, "Varus is back alive");
            RunAt150(match, varus, 420.0);
            TestAssert.Equal("run2", RunClip150(varus), $"skin {skin}: the fast run after a death");
        }
    }

    // A key only tapped ends the charge between two passes of VarusRunSpeed (0.25 s apart), which then never saw it: he kept Spell1_Walk for good.
    [Check("scripting.authored150-varus-run-clip-comes-back-however-the-charge-ends")]
    public static void VarusRunAfterEveryCharge()
    {
        var stuck = new List<string>();
        foreach (var speed in new[] { 0.0, 400.0 })
        {
            using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
            var varus = match.Hero(0);
            match.Hero(1).Position = new Position2(varus.Position.X + 3000.0, varus.Position.Z);
            match.Runtime.Tick(0.6);
            RunAt150(match, varus, speed);
            var clip = RunClip150(varus);
            TestAssert.Equal(speed > 0.0 ? "run2" : "run", clip, "before the charges");
            var aim = new Position2(varus.Position.X + 900.0, varus.Position.Z);

            void Charge(string how, int stepsBefore, int stepsHeld, Action? end)
            {
                for (var step = 0; step < stepsBefore; step++) match.Runtime.Tick(1.0 / 30.0);
                varus.SpellCooldowns[0] = 0.0;
                varus.Mana = varus.MaxMana;
                varus.Health = varus.MaxHealth;
                TestAssert.True(Cast150(match, varus, 0, aim), how + ": Piercing Arrow is drawn");
                for (var step = 0; step < stepsHeld; step++) match.Runtime.Tick(1.0 / 30.0);
                if (end is null) match.Runtime.Tick(5.5);
                else end();
                for (var step = 0; step < 45; step++) match.Runtime.Tick(1.0 / 30.0);
                TestAssert.False(HasBuff150(varus, "VarusQ"), how + ": the charge is over");
                if (RunClip150(varus) != clip) stuck.Add($"speed {varus.Speed:0}, {how}: {RunClip150(varus)}");
                RunAt150(match, varus, 0.0); // another speed and back: one stuck clip does not spoil the next charge
                RunAt150(match, varus, 440.0);
                RunAt150(match, varus, speed);
            }

            void Control(BuffType type)
            {
                match.Runtime.Buffs.AddBuff(varus, "ProbeControl", type, 0.5, match.Hero(1).NetId, new BuffPayload());
            }

            // Every place of the press on the 0.25 s grid, for keys held 0 to 0.3 s.
            for (var before = 0; before < 8; before++)
                foreach (var held in new[] { 0, 4, 9 })
                    Charge($"released after {held} steps, pressed {before} steps later", before, held, () => Charge150(match, 0, 0, aim, released: true));
            for (var before = 0; before < 8; before++)
                foreach (var held in new[] { 3 })
                {
                    Charge($"stunned after {held} steps, pressed {before} steps later", before, held, () => Control(BuffType.Stun));
                    Charge($"silenced after {held} steps, pressed {before} steps later", before, held, () => Control(BuffType.Silence));
                }
            Charge("held to the end", 0, 0, null);
        }
        TestAssert.True(stuck.Count == 0, "the run stayed the charge's: " + string.Join("; ", stuck));
    }

    // The same when he dies with the bow drawn.
    [Check("scripting.authored150-varus-run-clip-comes-back-after-a-death-in-the-charge")]
    public static void VarusRunAfterADeathInTheCharge()
    {
        foreach (var held in new[] { 1, 4 })
            for (var before = 0; before < 8; before++)
            {
                using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
                var varus = match.Hero(0);
                match.Hero(1).Position = new Position2(varus.Position.X + 300.0, varus.Position.Z);
                match.Runtime.Tick(0.6);
                for (var step = 0; step < before; step++) match.Runtime.Tick(1.0 / 30.0);
                TestAssert.True(Cast150(match, varus, 0, new Position2(varus.Position.X + 900.0, varus.Position.Z)), "Piercing Arrow is drawn");
                for (var step = 0; step < held; step++) match.Runtime.Tick(1.0 / 30.0);
                match.Runtime.Combat.Kill(varus, match.Hero(1).NetId);
                if (varus.RespawnAt <= 0.0) match.Runtime.Combat.ScheduleRespawn(varus);
                TestAssert.False(varus.Alive, "Varus is dead");
                for (var t = 0; t < 90 && !varus.Alive; t++) match.Runtime.Tick(1.0);
                TestAssert.True(varus.Alive, "Varus is back alive");
                match.Runtime.Tick(0.6);
                TestAssert.Equal("run", RunClip150(varus), $"killed {held} steps into the charge, pressed {before} steps later");
            }
    }
}
