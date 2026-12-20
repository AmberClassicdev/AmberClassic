using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Rengar as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Rengar's effect amounts are read raw: GameData's parsed effect table has none for his spells.
    private static double RawEffect150(string spell, int effect, int rank) =>
        GameData.Default.Spell(spell).Raw.TryGetValue(InibinReader.KeyHash($"SpellData*Effect{effect}Level{rank}Amount"), out var value)
            ? value.AsDouble() : throw new InvalidDataException($"{spell} effect {effect}");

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
        annie.Position = new Position2(rengar.Position.X + 1500.0, rengar.Position.Z);
        rengar.Mana = 0.0;
        TestAssert.True(Cast150(match, rengar, 3, rengar.Position), "Thrill of the Hunt is cast");
        match.Runtime.Tick(0.3);
        TestAssert.False(HasBuff150(rengar, "RengarR"), "not stealthed yet: the stealth comes about a second after the cast");
        TestAssert.True(HasBuff150(rengar, "RengarR_Internal"), "the wait is running");
        match.Runtime.Tick(1.0);
        TestAssert.True(HasBuff150(rengar, "RengarR"), "stealthed");
        TestAssert.True(HasBuff150(annie, "RengarRTrack"), "Annie is tracked");
        Drops150(match, annie, 2.0);
        TestAssert.True(rengar.Mana >= 2.0, "Ferocity builds: " + rengar.Mana);
        rengar.SpellCooldowns[0] = 0.0;
        TestAssert.True(Cast150(match, rengar, 0, rengar.Position), "Savagery");
        match.Runtime.Tick(0.1);
        TestAssert.False(HasBuff150(rengar, "RengarR"), "an ability ends the hunt");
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
        for (var i = 0; i < 15 && !leapt; i++) { match.Runtime.Tick(1.0 / 30.0); leapt = HasBuff150(rengar, "RengarNewPassiveBuffDash"); }
        TestAssert.True(leapt, "he leaps");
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
        match.Runtime.Tick(0.5);
        match.Runtime.HeroStats.Refresh(rengar);
        TestAssert.Equal(9, Stacks150(rengar, "RengarTrophyStacks"), "nine trophies");
        TestAssert.Near(speed + 25.0, rengar.Speed, 1.0, "+25 movement speed from six trophies");
    }
}
