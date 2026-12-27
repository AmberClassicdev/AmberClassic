using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Combat;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Rengar as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Rengar's effect amounts are read raw: GameData's parsed effect table has none for his spells.
    private static double RawEffect150(string spell, int effect, int rank) =>
        GameData.Default.Spell(spell).Raw.TryGetValue(InibinReader.KeyHash($"SpellData*Effect{effect}Level{rank}Amount"), out var value)
            ? value.AsDouble() : throw new InvalidDataException($"{spell} effect {effect}");

    [Check("scripting.authored150-rengar-tooltips-show-the-ferocity-bonus-and-the-stealth-time")]
    public static void RengarTooltips150()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        match.Runtime.Tick(0.5);
        var q = rengar.ScriptSpellTooltips[0][0];
        var r = rengar.ScriptSpellTooltips[3][0];
        TestAssert.True(q > 0, $"Savagery @f1@ is the Ferocity bonus ({q:0.00})");
        TestAssert.Near(5, r, 1e-3, "Thrill of the Hunt @f1@ is 5 seconds (Riot's 130 of 150 samples)");
    }

    // Riot (15 replays, 1 157 casts): 0 at the cast, the rank's cooldown from the hit or from the buff's end 5 s later, no cast in between.
    [Check("scripting.authored150-rengar-savagery-cooldown-runs-from-the-hit")]
    public static void RengarQCooldown()
    {
        foreach (var hits in new[] { true, false })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(rengar.Position.X + 120.0, rengar.Position.Z);
            rengar.Mana = 0.0;
            RealHealth150(match, annie);
            TestAssert.True(Cast150(match, rengar, 0, rengar.Position), "Savagery is cast");
            for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.Near(0.0, rengar.SpellCooldowns[0], 0.01, "no cooldown while the attack is ready");
            TestAssert.False(Cast150(match, rengar, 0, rengar.Position), "not cast twice");
            if (hits) Attack150(match, 0, annie);
            var waited = 0.0;
            for (; waited < 6.0 && rengar.SpellCooldowns[0] < 1.0; waited += 1.0 / 30.0) match.Runtime.Tick(1.0 / 30.0);
            Console.WriteLine($"hits {hits}: {rengar.SpellCooldowns[0]:0.00} s after {waited:0.00} s");
            TestAssert.Near(8.0, rengar.SpellCooldowns[0], 0.1, "the rank's cooldown");
            TestAssert.True(hits ? waited < 1.0 : waited is > 3.9 and < 4.4, "from the hit, or from the buff's end");
            TestAssert.False(HasBuff150(rengar, "RengarQBuff"), "the attack is spent");
        }
    }

    [Check("scripting.authored150-rengar-battle-roar-tooltip-shows-its-cooldown-before-it-is-learned")]
    public static void RengarWCooldownTooltip()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        for (var rank = 0; rank <= 5; rank++)
        {
            rengar.SpellRanks[1] = rank;
            match.Runtime.Tick(0.6);
            var now = 16.0 - Math.Max(rank, 1);
            TestAssert.Near(now, rengar.ScriptSpellTooltips[1][1], 0.01, $"rank {rank}: @f2@ is the cooldown");
            TestAssert.Near(rank == 5 ? now : now - 1.0, rengar.ScriptSpellTooltips[1][2], 0.01, $"rank {rank}: @f3@ is the next rank's");
        }
    }

    // The same line of Syndra's Force of Will is @f1@ (Riot's 1.0.0.150 replay: 11.52, 10.56 ... with 4 % cooldown reduction).
    [Check("scripting.authored150-syndra-force-of-will-tooltip-shows-its-cooldown")]
    public static void SyndraWCooldownTooltip()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        for (var rank = 1; rank <= 5; rank++)
        {
            syndra.SpellRanks[1] = rank;
            match.Runtime.Tick(0.6);
            TestAssert.Near(13.0 - rank, syndra.ScriptSpellTooltips[1][0], 0.01, $"rank {rank}: @f1@ is the cooldown");
        }
    }

    // Undertow and Two-Shiv Poison add his bonus attack damage; their tooltips show it (Riot's 1.0.0.151 replays), never +0.
    [Check("scripting.authored150-olaf-and-shaco-tooltips-show-their-bonus-attack-damage")]
    public static void OlafShacoTooltips()
    {
        foreach (var (champion, slot) in new[] { ("Olaf", 0), ("Shaco", 2) })
        {
            using var match = new Match(champion, Team.Order, enemyChampion: "Annie");
            var hero = match.Hero(0);
            hero.Inventory = [new InventorySlot(1038), null, null, null, null, null];
            match.Runtime.HeroStats.Refresh(hero);
            for (var i = 0; i < 24; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.Near(45.0, hero.ScriptSpellTooltips[slot][0], 0.01, champion + " with a B. F. Sword");
        }
    }

    // Riot's replays (one of 1.0.0.150, twelve of 1.0.0.151, 1.0.0.152), armor taken out with the plain attacks on the same target:
    // the empowered Q is Effect1 + 2.0 total AD, the empowered W and E hit exactly like the plain ones (118.9 and 118.9 in the 150 replay).
    [Check("scripting.authored150-rengar-plain-and-empowered-damage-match-riot-and-the-tooltip")]
    public static void RengarRatios()
    {
        for (var rank = 1; rank <= 5; rank++)
            foreach (var empowered in new[] { false, true })
                for (var slot = 0; slot < 3; slot++)
                {
                    using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
                    var rengar = match.Hero(0);
                    var annie = match.Hero(1);
                    rengar.Level = 9;
                    for (var s = 0; s < 3; s++) rengar.SpellRanks[s] = rank;
                    rengar.Inventory = [new InventorySlot(1038), new InventorySlot(1058), null, null, null, null];
                    annie.Level = 18;
                    annie.Position = new Position2(rengar.Position.X + 120.0, rengar.Position.Z);
                    match.Runtime.Tick(0.6);
                    RealHealth150(match, rengar);
                    RealHealth150(match, annie);
                    rengar.Mana = empowered ? 5.0 : 0.0;
                    match.Runtime.Tick(0.3);
                    var ad = rengar.AttackDamage;
                    var bonusAd = ad - GameData.Default.StatsAtLevel(GameData.Default.Champion("Rengar"), rengar.Level).AttackDamage;
                    TestAssert.Near(ad, rengar.ScriptSpellTooltips[0][0], 0.05, $"rank {rank}: Savagery @f1@ is his total attack damage");
                    var expected = slot switch
                    {
                        0 => Mitigated150(RawEffect150("RengarQ", 1, rank) + (empowered ? 2.0 : 1.0) * ad, annie.Armor),
                        1 => Mitigated150(RawEffect150("RengarW", 5, rank) + 0.8 * rengar.AbilityPower, annie.SpellBlock),
                        _ => Mitigated150(RawEffect150("RengarE", 1, rank) + 0.7 * bonusAd, annie.Armor),
                    };
                    var full = annie.Health;
                    TestAssert.True(Cast150(match, rengar, slot, slot == 2 ? annie.Position : rengar.Position, slot == 2 ? annie : null), "cast");
                    if (slot == 0) { match.Runtime.Tick(0.1); Attack150(match, 0, annie); }
                    // Battle Roar hits in the cast frame.
                    var roar = full - annie.Health;
                    var drops = Drops150(match, annie, 1.0);
                    if (roar > 1.0) drops.Insert(0, (0.0, roar));
                    var name = $"{"QWE"[slot]} rank {rank}{(empowered ? " empowered" : "")} (AD {ad:0.0}, bonus {bonusAd:0.0}, AP {rengar.AbilityPower:0.0})";
                    Console.WriteLine($"{name}: expected {expected:0.0}, dealt {string.Join(", ", drops)}, @f1@ {rengar.ScriptSpellTooltips[0][0]:0.0}");
                    TestAssert.True(drops.Count > 0, name + " hits");
                    TestAssert.Near(expected, drops[0].Damage, 1.0, name);
                }
    }

    [Check("scripting.authored150-rengar-q-empowers-the-next-attack-and-gives-ferocity")]
    public static void RengarQ()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 120.0, rengar.Position.Z);
        rengar.Mana = 0.0;
        TestAssert.True(Cast150(match, rengar, 0, rengar.Position), "Savagery is cast");
        match.Runtime.Tick(0.3);
        TestAssert.True(HasBuff150(rengar, "RengarQBuff"), "the next attack is ready");
        RealHealth150(match, annie);
        Attack150(match, 0, annie);
        var drops = Drops150(match, annie, 1.5);
        // 1.0.0.150 tooltip: the attack deals Effect1 more; the share of his attack damage is the Ferocity bonus.
        var bonus = Mitigated150(RawEffect150("RengarQ", 1, 1), annie.Armor);
        // The bonus lands with the attack itself.
        var attack = Mitigated150(rengar.AttackDamage, annie.Armor);
        TestAssert.True(drops.Any(d => Math.Abs(d.Damage - bonus - attack) < 2.0), $"the attack and its bonus ({attack:0.0} + {bonus:0.0}): " + string.Join(", ", drops));
        TestAssert.True(HasBuff150(rengar, "RengarQBuffBonus"), "then attack speed");
        TestAssert.Near(1.0, rengar.Mana, 0.01, "one Ferocity (MaxMana " + rengar.MaxMana + ")");
    }

    [Check("scripting.authored150-rengar-w-roars-and-five-ferocity-heals")]
    public static void RengarW()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 200.0, rengar.Position.Z);
        rengar.Mana = 0.0;
        RealHealth150(match, annie);
        var before = annie.Health;
        TestAssert.True(Cast150(match, rengar, 1, rengar.Position), "Battle Roar is cast");
        Drops150(match, annie, 0.5);
        TestAssert.Near(Mitigated150(RawEffect150("RengarW", 5, 1) + Ap150(rengar, "RengarW"), annie.SpellBlock), before - annie.Health, 2.0, "the roar's damage");
        TestAssert.True(HasBuff150(rengar, "RengarWArmorMR"), "armor and magic resist");
        TestAssert.True(rengar.SpellCooldowns[1] > 10.0, "a cooldown: " + rengar.SpellCooldowns[1]);
        TestAssert.Near(1.0, rengar.Mana, 0.01, "one Ferocity");

        rengar.SpellCooldowns[1] = 0.0;
        rengar.Mana = 5.0;
        RealHealth150(match, rengar);
        rengar.Health = rengar.MaxHealth * 0.5;
        var low = rengar.Health;
        TestAssert.True(Cast150(match, rengar, 1, rengar.Position), "an empowered roar");
        Drops150(match, annie, 0.5);
        TestAssert.True(rengar.Health > low + rengar.MaxHealth * 0.14, "heals 15 %: " + (rengar.Health - low));
        TestAssert.Near(0.0, rengar.Mana, 0.01, "the Ferocity is spent");
    }

    [Check("scripting.authored150-rengar-e-slows-or-roots-when-empowered")]
    public static void RengarE()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 400.0, rengar.Position.Z);
        rengar.Mana = 0.0;
        RealHealth150(match, annie);
        var before = annie.Health;
        TestAssert.True(Cast150(match, rengar, 2, annie.Position, annie), "Bola Strike is cast");
        var slowed = false;
        for (var i = 0; i < 45 && !slowed; i++) { match.Runtime.Tick(1.0 / 30.0); slowed = HasBuff150(annie, "RengarESlow"); }
        TestAssert.True(slowed, "slowed");
        // The ratio is on bonus attack damage; without items there is none.
        TestAssert.Near(Mitigated150(RawEffect150("RengarE", 1, 1), annie.Armor),
            before - annie.Health, 2.0, "the bola's damage");
        TestAssert.False(HasBuff150(annie, "RengarEFinalMAX"), "not rooted");

        Drops150(match, annie, 3.0);
        rengar.SpellCooldowns[2] = 0.0;
        rengar.Mana = 5.0;
        TestAssert.True(Cast150(match, rengar, 2, annie.Position, annie), "an empowered bola");
        var rooted = false;
        for (var i = 0; i < 45 && !rooted; i++) { match.Runtime.Tick(1.0 / 30.0); rooted = HasBuff150(annie, "RengarEFinalMAX"); }
        TestAssert.True(rooted, "rooted");
    }

    [Check("scripting.authored150-rengar-r-stealths-and-builds-ferocity")]
    public static void RengarR()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 900.0, rengar.Position.Z);
        rengar.Mana = 0.0;
        TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
        match.Runtime.Tick(0.3);
        TestAssert.False(HasBuff150(rengar, "RengarR"), "not stealthed yet: the stealth comes about a second after the cast");
        TestAssert.True(HasBuff150(rengar, "RengarR_Internal"), "the wait is running");
        TestAssert.Equal(1, rengar.ScriptFades.Count, "the cast fades the model (Riot: 0.2 over 0.75 s)");
        match.Runtime.Tick(1.0);
        TestAssert.True(HasBuff150(rengar, "RengarR"), "stealthed");
        TestAssert.Equal(2, rengar.ScriptFades.Count, "the stealth fades it again (0.2 over 0.1 s)");
        TestAssert.True(rengar.ScriptFades.All(layer => Math.Abs(layer.Item2 - 0.2) < 1e-6), "both fades go to 0.2");
        match.Runtime.Tick(0.3);
        TestAssert.True(HasBuff150(annie, "RengarRTrack"), "the hunt pulses on Annie");
        TestAssert.True(HasBuff150(annie, "RengarRTrack"), "Annie is tracked");
        Drops150(match, annie, 2.0);
        TestAssert.True(rengar.Mana >= 2.0, "Ferocity builds: " + rengar.Mana);
        rengar.SpellCooldowns[1] = 0.0;
        TestAssert.True(Cast150(match, rengar, 1, rengar.Position), "Battle Roar");
        match.Runtime.Tick(0.1);
        TestAssert.False(HasBuff150(rengar, "RengarR"), "Battle Roar ends the hunt");
        TestAssert.True(rengar.ScriptFades.Count == 1 && rengar.ScriptFades[0].Item2 >= 1.0f, "the end gives the opacity back (1 over 0.5 s replaces the layers)");
    }

    // Riot (1.0.0.151 replays): RengarR stayed on after 12 Savagery casts in the stealth, until the attack was launched or the leap began
    // (up to 1.1 s later); Battle Roar (3) and Bola Strike (1) took it away in their own frame.
    [Check("scripting.authored150-rengar-savagery-keeps-the-hunt-until-the-attack")]
    public static void RengarHuntEnds()
    {
        foreach (var slot in new[] { 0, 1, 2 })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(rengar.Position.X + 700.0, rengar.Position.Z);
            RealHealth150(match, annie);
            TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
            for (var i = 0; i < 39; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.True(HasBuff150(rengar, "RengarR"), "stealthed");
            rengar.Mana = 0.0;
            TestAssert.True(Cast150(match, rengar, slot, annie.Position, slot == 2 ? annie : null), $"slot {slot} is cast");
            for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.Equal(slot == 0, HasBuff150(rengar, "RengarR"), $"still stealthed a second after slot {slot}");
            if (slot != 0) continue;
            annie.Position = new Position2(rengar.Position.X + 150.0, rengar.Position.Z);
            Attack150(match, 0, annie);
            for (var i = 0; i < 30; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.False(HasBuff150(rengar, "RengarR"), "the attack ends the hunt");
        }
    }

    [Check("scripting.authored150-rengar-leaps-from-stealth-at-his-target")]
    public static void RengarLeap()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 500.0, rengar.Position.Z);
        TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
        match.Runtime.Tick(1.3);
        var start = rengar.Position;
        Attack150(match, 0, annie);
        var leapt = false;
        match.Clear();
        for (var i = 0; i < 15 && !leapt; i++) { match.Runtime.Tick(1.0 / 30.0); leapt = HasBuff150(rengar, "RengarNewPassiveBuffDash"); }
        TestAssert.True(leapt, "he leaps");
        TestAssert.False(HasBuff150(rengar, "RengarR"), "the hunt ends as the leap begins (Riot), not at the landing");
        var leap = string.Join("\n", Steps150(match, 0.3));
        TestAssert.True(leap.Contains("PlayAnimation") && leap.Contains("Spell5"), "the leap plays Spell5 with its playback time:\n" + leap);
        Drops150(match, annie, 0.6);
        TestAssert.True(Dist150(rengar.Position, annie.Position) < 250.0, "next to Annie: " + Dist150(rengar.Position, annie.Position));
    }

    // Discord report of 20 December 2026 ("Passive Jump doesnt count as a Autoattack"): Riot's 1.0.0.151 server dealt the attack's damage as
    // Rengar landed (230 of 247 leaps), with no attack packet and no windup after the landing.
    [Check("scripting.authored150-rengar-leap-lands-his-attack")]
    public static void RengarLeapAttack()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 500.0, rengar.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
        match.Runtime.Tick(1.3);
        Attack150(match, 0, annie);
        int? landed = null, hit = null;
        var hits = 0;
        var was = false;
        var health = annie.Health;
        for (var frame = 0; frame < 45; frame++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            var dashing = HasBuff150(rengar, "RengarNewPassiveBuffDash");
            if (was && !dashing) landed ??= frame;
            was = dashing;
            if (health - annie.Health > 1.0) { hit ??= frame; hits++; }
            health = annie.Health;
        }
        TestAssert.True(landed is not null, "he leaps and lands");
        TestAssert.True(hit is not null && hit - landed <= 1, $"the attack lands with him (landed frame {landed}, hit frame {hit})");
        TestAssert.Equal(1, hits, "one attack in the second after the landing: the next one waits for his attack timer");
    }

    // Discord report of 21 December 2026 ("E cant be cast mid air"). Riot's 1.0.0.151 server took Q, W and E casts during a leap (16 casts in
    // 141 leaps of the replays), and the leap clip (Spell5, Lock false) does not hold a cast.
    [Check("scripting.authored150-rengar-casts-during-his-leap")]
    public static void RengarCastsDuringHisLeap()
    {
        foreach (var slot in new[] { 2, 0, 1 })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(rengar.Position.X + 600.0, rengar.Position.Z);
            TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
            match.Runtime.Tick(1.3);
            Attack150(match, 0, annie);
            var leapt = false;
            for (var i = 0; i < 15 && !leapt; i++) { match.Runtime.Tick(1.0 / 30.0); leapt = HasBuff150(rengar, "RengarNewPassiveBuffDash"); }
            TestAssert.True(leapt, "he leaps");
            match.Runtime.Tick(0.05);
            TestAssert.True(HasBuff150(rengar, "RengarNewPassiveBuffDash"), "still in the air");
            rengar.Mana = 0.0;
            match.Clear();
            TestAssert.True(Cast150(match, rengar, slot, annie.Position, slot == 2 ? annie : null), $"slot {slot} is accepted in the air");
            var air = string.Join("\n", Steps150(match, 0.4));
            TestAssert.True(air.Contains("CastSpellAns"), $"slot {slot} is cast in the air, not only accepted:\n{air}");
        }
    }

    // Discord report of 21 December 2026 ("Q doesnt AA reset"). Riot's 1.0.0.151 server followed 703 of 887 Savagery casts with an attack
    // packet within 0.1 s (488 of them with his previous attack under 0.8 s earlier); Wild Cry 12 %, Bola Strike 0.
    [Check("scripting.authored150-rengar-q-resets-his-attack")]
    public static void RengarQResetsHisAttack()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 120.0, rengar.Position.Z);
        RealHealth150(match, annie);
        Attack150(match, 0, annie);
        var hit = Drops150(match, annie, 2.0);
        TestAssert.True(hit.Count >= 1, "his first attack lands");
        // Just after a hit, the next attack is a whole attack interval away; the Q must bring it forward.
        match.Runtime.Tick(0.1);
        TestAssert.True(Cast150(match, rengar, 0, rengar.Position), "Savagery is cast");
        var after = Drops150(match, annie, 0.4);
        TestAssert.True(after.Count >= 1, "an attack lands within 0.4 s of the Q: " + string.Join(", ", after));
    }

    // Player report of 22 December 2026 ("Rengar Q animation not playing"). Riot's servers swap the four attack clips as Savagery's attack
    // starts (Spell1 within 50 between the bodies, else Spell1_Long) and take the swap away as the next attack or leap starts.
    [Check("scripting.authored150-rengar-q-swings-with-its-own-clip")]
    public static void RengarQClip()
    {
        foreach (var skin in new[] { 0, 1 })
        foreach (var ferocity in new[] { 0.0, 5.0 })
        foreach (var (gap, clip) in new[] { (30.0, "Spell1"), (80.0, "Spell1_Long") })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            rengar.SkinId = skin;
            annie.Position = new Position2(rengar.Position.X + HitRadius.Of(rengar) + HitRadius.Of(annie) + gap, rengar.Position.Z);
            RealHealth150(match, annie);
            rengar.Mana = ferocity;
            var label = $"skin {skin}, Ferocity {ferocity}, gap {gap}";
            TestAssert.True(Cast150(match, rengar, 0, rengar.Position), "Savagery is cast");
            TestAssert.Equal(0, rengar.ScriptAnimationOverrides.Count, label + ": the cast alone swaps nothing");
            match.Clear();
            Attack150(match, 0, annie);
            var steps = string.Join("\n", Steps150(match, 0.5));
            Console.WriteLine($"{label}:\n{steps}");
            var set = steps.IndexOf("SetAnimStates", StringComparison.Ordinal);
            var attack = steps.IndexOf("BasicAttack", StringComparison.Ordinal);
            TestAssert.True(set >= 0 && attack > set, label + ": the swap is sent before the attack");
            foreach (var name in new[] { "attack1", "attack2", "attack3", "crit" })
                TestAssert.Equal(clip, rengar.ScriptAnimationOverrides.GetValueOrDefault(name), $"{label}: {name}");
            for (var i = 0; i < 90 && rengar.ScriptAnimationOverrides.Count > 0; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.Equal(0, rengar.ScriptAnimationOverrides.Count, label + ": the next attack has its own clip again");
            TestAssert.False(HasBuff150(rengar, "RengarQBuff"), label + ": after the empowered attack");
        }
    }

    // The leap with Savagery ready: Spell1_Long from the leap on, still there after the landing hit (which has no attack packet).
    [Check("scripting.authored150-rengar-leap-with-q-sets-the-long-clip")]
    public static void RengarLeapQClip()
    {
        foreach (var ready in new[] { true, false })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(rengar.Position.X + 500.0, rengar.Position.Z);
            RealHealth150(match, annie);
            if (ready) TestAssert.True(Cast150(match, rengar, 0, rengar.Position), "Savagery is cast");
            else rengar.ScriptAnimationOverrides["attack1"] = "Spell1";
            TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
            match.Runtime.Tick(1.3);
            Attack150(match, 0, annie);
            var leapt = false;
            for (var i = 0; i < 15 && !leapt; i++) { match.Runtime.Tick(1.0 / 30.0); leapt = HasBuff150(rengar, "RengarNewPassiveBuffDash"); }
            TestAssert.True(leapt, "he leaps");
            var expected = ready ? "Spell1_Long" : null;
            TestAssert.Equal(expected, rengar.ScriptAnimationOverrides.GetValueOrDefault("attack1"), $"Q ready {ready}: at the leap");
            for (var i = 0; i < 30 && HasBuff150(rengar, "RengarNewPassiveBuffDash"); i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.False(HasBuff150(rengar, "RengarNewPassiveBuffDash"), "he lands");
            TestAssert.Equal(expected, rengar.ScriptAnimationOverrides.GetValueOrDefault("attack1"), $"Q ready {ready}: the landing hit changes nothing");
        }
    }

    // Riot's 1.0.0.150/151 replays: run1_fast from 390 movement speed (381.1 and 388.5 keep the plain run), Run2 while he is stealthed, sent again
    // on every pass, and the clip of his speed after the hunt.
    [Check("scripting.authored150-rengar-run-clip-follows-his-speed")]
    public static void RengarRun()
    {
        foreach (var skin in new[] { 0, 1 })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            rengar.SkinId = skin;
            match.Hero(1).Position = new Position2(rengar.Position.X + 3000.0, rengar.Position.Z);
            string? Run() => rengar.ScriptAnimationOverrides.GetValueOrDefault("run");
            void SpeedUpTo(double speed)
            {
                if (rengar.Buffs.FirstOrDefault(b => b.Name == "ProbeHaste") is { } old) match.Runtime.Buffs.RemoveBuff(rengar, old.Slot);
                match.Runtime.Tick(0.1);
                if (speed > rengar.Speed)
                    match.Runtime.Buffs.AddBuff(rengar, "ProbeHaste", BuffType.Haste, 60.0, rengar.NetId, new BuffPayload { MoveSpeedPercent = speed / rengar.Speed - 1.0 });
                match.Runtime.Tick(0.6);
            }
            match.Runtime.Tick(0.6);
            TestAssert.Equal(null, Run(), $"skin {skin}: the plain run at {rengar.Speed}");
            SpeedUpTo(388.5);
            TestAssert.Near(388.5, rengar.Speed, 0.1, "the haste");
            TestAssert.Equal(null, Run(), $"skin {skin}: the plain run at 388.5");
            SpeedUpTo(390.1);
            TestAssert.Near(390.1, rengar.Speed, 0.1, "the haste");
            TestAssert.Equal("run1_fast", Run(), $"skin {skin}: the fast run at 390.1");
            match.Clear();
            match.Runtime.Tick(2.0);
            TestAssert.False(string.Join("\n", Steps150(match, 0.5)).Contains("SetAnimStates"), $"skin {skin}: sent once, not on every pass");
            foreach (var fast in new[] { true, false })
            {
                if (!fast) SpeedUpTo(0.0);
                rengar.SpellCooldowns[3] = 0.0;
                TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
                match.Runtime.Tick(1.6);
                TestAssert.True(HasBuff150(rengar, "RengarR"), "stealthed");
                TestAssert.Equal("Run2", Run(), $"skin {skin}, fast {fast}: the stalking run");
                match.Clear();
                var sent = string.Join("\n", Steps150(match, 1.04)).Split("SetAnimStates").Length - 1;
                TestAssert.True(sent is 3 or 4 or 5, $"skin {skin}, fast {fast}: sent on every pass ({sent} in 1.04 s)");
                rengar.SpellCooldowns[1] = 0.0;
                TestAssert.True(Cast150(match, rengar, 1, rengar.Position), "Battle Roar ends the hunt");
                match.Runtime.Tick(0.4);
                TestAssert.False(HasBuff150(rengar, "RengarR"), "the hunt is over");
                TestAssert.Equal(fast ? "run1_fast" : null, Run(), $"skin {skin}, fast {fast}: the clip of his speed again ({rengar.Speed})");
            }
            // The stub says PersistsThroughDeath: still followed after a death.
            rengar.Alive = false;
            rengar.Health = 0.0;
            match.Runtime.Combat.ScheduleRespawn(rengar);
            for (var t = 0; t < 90 && !rengar.Alive; t++) match.Runtime.Tick(1.0);
            TestAssert.True(rengar.Alive, "Rengar is back alive");
            SpeedUpTo(420.0);
            TestAssert.Equal("run1_fast", Run(), $"skin {skin}: the fast run after a death");
        }
    }

    [Check("scripting.authored150-rengar-bonetooth-necklace-counts-trophies")]
    public static void RengarBonetooth()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 150.0, rengar.Position.Z);
        match.Runtime.HeroStats.Refresh(rengar);
        var damage = rengar.AttackDamage;
        var speed = rengar.Speed;
        rengar.Inventory = [new InventorySlot(3166), null, null, null, null, null];
        match.Runtime.Tick(0.5);
        match.Runtime.HeroStats.Refresh(rengar);
        TestAssert.Near(damage + 2.0 * rengar.Level, rengar.AttackDamage, 0.01, "+2 attack damage per level");
        var item = match.Runtime.Spells.ItemScripts!.LoadoutOf(rengar)!.Item(0)!;

        RealHealth150(match, annie);
        annie.Health = 1.0;
        match.Attack(0, annie);
        for (var i = 0; i < 90 && annie.Alive; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.False(annie.Alive, "Annie dies");
        match.Runtime.Tick(0.5);
        TestAssert.Near(1.0, Convert.ToDouble(item.InstanceVars["Trophies"]), 0.01, "a trophy for the kill");
        TestAssert.Equal(1, Stacks150(rengar, "RengarTrophyStacks"), "shown on Rengar");

        item.InstanceVars["Trophies"] = 9.0;
        // One pass of his to count the trophies, the next for the stats they give.
        for (var i = 0; i < 20; i++) match.Runtime.Tick(1.0 / 30.0);
        match.Runtime.HeroStats.Refresh(rengar);
        TestAssert.Equal(9, Stacks150(rengar, "RengarTrophyStacks"), "nine trophies");
        TestAssert.Near(speed + 25.0, rengar.Speed, 1.0, "+25 movement speed from six trophies");
    }

    // Riot 1.0.0.151 spectator replays (16 with Rengar): icon byte 0 on Q/W/E every 0.25 s below five Ferocity; at five, byte 1 on the
    // ranked slots and a 0.25 s cooldown on the three, whatever was left on them; the empowered cast puts the icons back in its own
    // frame and gives each basic ability back what was left of its cooldown (wiki 13/11/2012: the two sets do not share cooldowns).
    [Check("scripting.authored150-rengar-five-ferocity-swaps-the-icons")]
    public static void RengarEmpoweredIcons()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(rengar.Position.X + 300.0, rengar.Position.Z);
        rengar.SpellRanks[0] = 1; rengar.SpellRanks[1] = 0; rengar.SpellRanks[2] = 1;
        rengar.Mana = 0.0;
        match.Runtime.Tick(0.3);
        byte Icon(int slot) => rengar.SpellSlotIcons.TryGetValue((byte)slot, out var icon) ? icon : (byte)0xFF;
        for (var slot = 0; slot < 3; slot++) TestAssert.Equal((byte)0, Icon(slot), $"slot {slot} normal below five Ferocity");

        rengar.SpellCooldowns[0] = 6.0; rengar.SpellCooldowns[1] = 0.0; rengar.SpellCooldowns[2] = 0.0;
        rengar.Mana = 5.0;
        match.Runtime.Tick(0.27);
        TestAssert.Equal((byte)1, Icon(0), "Q empowered");
        TestAssert.Equal((byte)0, Icon(1), "W not ranked: no empowered icon");
        TestAssert.Equal((byte)1, Icon(2), "E empowered");
        for (var slot = 0; slot < 3; slot++)
            TestAssert.True(rengar.SpellCooldowns[slot] > 0.0 && rengar.SpellCooldowns[slot] <= 0.25, $"slot {slot} locked 0.25 s, Q's 6 s too: {rengar.SpellCooldowns[slot]}");

        rengar.SpellRanks[1] = 1;
        match.Runtime.Tick(0.3);
        TestAssert.Equal((byte)1, Icon(1), "W ranked while full");

        TestAssert.True(Cast150(match, rengar, 1, rengar.Position), "an empowered roar while Q's basic cooldown runs");
        for (var slot = 0; slot < 3; slot++) TestAssert.Equal((byte)0, Icon(slot), $"slot {slot} back to normal");
        TestAssert.Near(0.0, rengar.Mana, 0.01, "Ferocity spent");
        // The roar's cast frame gives the cooldowns back.
        match.Runtime.Tick(0.3);
        // Q: 6 s minus the ~0.9 s since five; W and E: ready (the empowered roar costs W nothing).
        TestAssert.Near(5.1, rengar.SpellCooldowns[0], 0.2, "Q's basic cooldown back");
        TestAssert.Near(0.0, rengar.SpellCooldowns[1], 0.05, "W free: the empowered roar has no cooldown");
        TestAssert.Near(0.0, rengar.SpellCooldowns[2], 0.05, "E ready");
        TestAssert.True(Cast150(match, rengar, 1, rengar.Position), "the basic roar right after the empowered one");
        TestAssert.True(rengar.SpellCooldowns[1] > 10.0, "the basic roar has its cooldown: " + rengar.SpellCooldowns[1]);

        // The bola the same way: an empowered E while the basic one still has 4 s left leaves it 4 s minus the time at five.
        rengar.SpellCooldowns[0] = 0.0; rengar.SpellCooldowns[2] = 4.0;
        rengar.Mana = 5.0;
        match.Runtime.Tick(0.3);
        TestAssert.True(rengar.SpellCooldowns[2] <= 0.25, "E locked 0.25 s: " + rengar.SpellCooldowns[2]);
        match.Runtime.Tick(0.3);
        TestAssert.True(Cast150(match, rengar, 2, annie.Position, annie), "an empowered bola while the basic one recharges");
        match.Runtime.Tick(0.5);
        TestAssert.Near(0.0, rengar.Mana, 1.01, "Ferocity spent (the bola may give one back)");
        TestAssert.True(rengar.SpellCooldowns[2] is > 2.0 and < 3.8, "E's basic cooldown back: " + rengar.SpellCooldowns[2]);
    }

    // Unseen Predator just after the brush, as Riot's servers had it (1.0.0.150, 151 and 152 replays, 349 leaps): it still starts about half a second
    // after he left the brush (the buff went away 0.35 to 0.65 s after it, 599 times), at a target from 296 centre to centre (30 leaps under 380)
    // to 600 between the bodies (730 between two champions' centres).
    [Check("scripting.authored150-rengar-leaps-just-after-the-brush")]
    public static void RengarLeapAfterBrush()
    {
        foreach (var (wait, distance, expected) in new[]
        {
            (0.0, 500.0, true), (0.2, 500.0, true), (0.35, 500.0, true), (0.75, 500.0, false),
            (0.0, 700.0, true), (0.2, 700.0, true), (0.35, 700.0, true), (0.0, 790.0, false),
            (0.0, 340.0, true), (0.35, 340.0, true), (0.75, 340.0, false), (0.0, 270.0, false),
        })
        {
            using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
            var rengar = match.Hero(0);
            var annie = match.Hero(1);
            var grid = match.Runtime.Movement.Navigation;
            var (inside, outside, prey) = BrushEdge150(grid, rengar.SelectionRadius, distance);
            rengar.Position = inside;
            annie.Position = prey;
            for (var i = 0; i < 9; i++) match.Runtime.Tick(1.0 / 30.0);
            TestAssert.True(HasBuff150(rengar, "RengarNewPassiveBuff"), "in the brush, his next attack leaps");
            rengar.Position = outside;
            for (var t = 0.0; t < wait - 1e-9; t += 1.0 / 60.0) match.Runtime.Tick(1.0 / 60.0);
            Attack150(match, 0, annie);
            var leapt = false;
            // Four frames: he walks 40 nearer at most.
            for (var i = 0; i < 4 && !leapt; i++) { match.Runtime.Tick(1.0 / 30.0); leapt = HasBuff150(rengar, "RengarNewPassiveBuffDash"); }
            TestAssert.Equal(expected, leapt, $"attack ordered {wait:0.00} s after the brush at a target {distance:0} away");
        }
    }

    // A cell of brush, the open cell beside it and an open spot at that distance from it.
    private static (Position2 Inside, Position2 Outside, Position2 Prey) BrushEdge150(Amberline.Data.NavigationGrid grid, double radius, double distance)
    {
        for (var index = 0; index < grid.BrushLabels.Count; index++)
        {
            if (grid.BrushLabels[index] == 0) continue;
            var inside = grid.CellToWorld(new NavCell(index % grid.CountX, index / grid.CountX));
            if (!grid.IsMovementWalkable(inside) || grid.BrushIdAt(inside, radius) is null) continue;
            for (var turn = 0; turn < 16; turn++)
            {
                var (dx, dz) = (Math.Cos(turn * Math.PI / 8.0), Math.Sin(turn * Math.PI / 8.0));
                var outside = new Position2(inside.X + dx * 150.0, inside.Z + dz * 150.0);
                var clear = true;
                for (var at = 0.0; at <= distance && clear; at += 25.0)
                {
                    var point = new Position2(outside.X + dx * at, outside.Z + dz * at);
                    clear = grid.IsMovementWalkable(point) && grid.BrushIdAt(point, radius) is null;
                }
                if (clear) return (inside, outside, new Position2(outside.X + dx * distance, outside.Z + dz * distance));
            }
        }
        throw new InvalidOperationException("no open spot beside a brush");
    }
}
