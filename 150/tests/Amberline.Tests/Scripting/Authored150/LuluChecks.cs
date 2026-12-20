using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Lulu as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static Entity? Pix150(Match match) => match.Runtime.World.Entities.Values
        .FirstOrDefault(u => u.Alive && u.Buffs.Any(b => b.Name.Equals("LuluRobotBuddyPassive", StringComparison.OrdinalIgnoreCase)));

    [Check("scripting.authored150-lulu-pix-follows-her")]
    public static void LuluPixFollows()
    {
        using var match = new Match("Lulu", Team.Order, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        match.Runtime.Tick(0.5);
        var pix = Pix150(match);
        TestAssert.True(pix is not null, "Pix is there");
        TestAssert.True(Dist150(pix!.Position, lulu.Position) < 250.0, "beside Lulu: " + Dist150(pix.Position, lulu.Position));
        match.Runtime.Spells.HeroOrders?.StartMove(lulu, new Position2(lulu.Position.X - 900.0, lulu.Position.Z));
        Drops150(match, lulu, 4.0);
        TestAssert.True(Dist150(pix.Position, lulu.Position) < 250.0, "Pix kept up: " + Dist150(pix.Position, lulu.Position));
    }

    [Check("scripting.authored150-lulu-pix-fires-three-bolts-on-her-attack")]
    public static void LuluPixBolts()
    {
        using var match = new Match("Lulu", Team.Order, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(lulu.Position.X + 400.0, lulu.Position.Z);
        match.Runtime.Tick(0.5);
        RealHealth150(match, annie);
        Attack150(match, 0, annie);
        var drops = Drops150(match, annie, 1.2);
        var bolt = Mitigated150(15.0 / 3.0, annie.SpellBlock);
        // The bolts leave 0.13 s after the attack is released, 0.1 s apart (LuluFaerieMultishot.lua).
        TestAssert.Equal(4, drops.Count, "the attack and the bolts: " + string.Join(", ", drops));
        TestAssert.Equal(3, drops.Skip(1).Count(d => Math.Abs(d.Damage - bolt) < 0.6), $"three bolts of {bolt:0.00}: " + string.Join(", ", drops));
    }

    [Check("scripting.authored150-lulu-pix-fires-for-the-ally-it-helps")]
    public static void LuluPixBoltsForAnAlly()
    {
        // Pix with an ally (Help, Pix!) fires its three bolts on that ally's attack, cast by Lulu (LuluFaerieAttackAid.lua: the buff's Caster).
        // Cast by the attacking ally they read its CharVars (no Pix) and its extra slot 4 (bots' games of 20 December 2026: "Darius has no
        // extra spell 4", "BBGetUnitPosition has no unit").
        using var match = new Match("Lulu", Team.Order, ally: true, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        var annie = match.Hero(1);
        var mate = match.Hero(2);
        annie.Position = new Position2(lulu.Position.X + 600.0, lulu.Position.Z);
        mate.Position = new Position2(annie.Position.X - 150.0, annie.Position.Z);
        match.Runtime.Tick(0.5);
        TestAssert.True(Cast150(match, lulu, 2, mate.Position, mate), "Help, Pix! on the ally");
        match.Runtime.Tick(0.5);
        TestAssert.True(HasBuff150(mate, "LuluFaerieAttackAid"), "Pix is with the ally");
        RealHealth150(match, annie);
        Attack150(match, 2, annie);
        var drops = Drops150(match, annie, 1.2);
        var bolt = Mitigated150(15.0 / 3.0, annie.SpellBlock);
        TestAssert.Equal(3, drops.Count(d => Math.Abs(d.Damage - bolt) < 0.6), $"three bolts of {bolt:0.00}: " + string.Join(", ", drops));
    }

    [Check("scripting.authored150-lulu-w-polymorphs-elise-in-spider-form")]
    public static void LuluWOnSpiderElise()
    {
        // Whimsy on Elise in her spider form (a pushed layer with spells) puts the critter on top; when it ends she is a spider again, with
        // the spider's spells (150 copy of BbNativeHandlers.Slots.cs; before it the push was a script error and Elise stayed a spider).
        using var match = new Match("Lulu", Team.Order, enemyChampion: "Elise");
        var lulu = match.Hero(0);
        var elise = match.Hero(1);
        elise.Position = new Position2(lulu.Position.X + 400.0, lulu.Position.Z);
        match.Runtime.Tick(0.5);
        TestAssert.True(Cast150(match, elise, 3, elise.Position, elise), "Spider Form");
        match.Runtime.Tick(0.3);
        var spider = elise.ScriptCharacterData;
        TestAssert.True(spider is { OverrideSpells: true }, "Elise holds the spider layer");
        var spiderQ = elise.ActiveSpellNames.Count > 0 ? elise.ActiveSpellNames[0] : "";
        TestAssert.True(Cast150(match, lulu, 1, elise.Position, elise), "Whimsy on Elise");
        var morphed = false;
        for (var i = 0; i < 30 && !morphed; i++) { match.Runtime.Tick(1.0 / 30.0); morphed = HasBuff150(elise, "LuluWTwo"); }
        TestAssert.True(morphed, "Elise is a critter");
        TestAssert.True(elise.ScriptCharacterData is { } model && model.SkinName.Equals("LuluSquill", StringComparison.OrdinalIgnoreCase), "she looks it");
        TestAssert.Equal(spiderQ, elise.ActiveSpellNames[0], "her book stays the spider's");
        Drops150(match, elise, Effect150("LuluW", 3, 1) + 0.3);
        TestAssert.False(HasBuff150(elise, "LuluWTwo"), "the polymorph ends");
        TestAssert.True(elise.ScriptCharacterData is { } back && back.Id == spider!.Id, "and she is a spider again");
    }

    [Check("scripting.authored150-lulu-q-two-lances-hit-once-and-slow")]
    public static void LuluQ()
    {
        using var match = new Match("Lulu", Team.Order, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(lulu.Position.X + 600.0, lulu.Position.Z);
        match.Runtime.Tick(0.5);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, lulu, 0, annie.Position), "Glitterlance is cast");
        var slowed = false;
        var drops = new List<(double T, double Damage)>();
        var last = annie.Health;
        for (var i = 0; i < 45; i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            if (annie.Health < last - 0.01) drops.Add((i / 30.0, last - annie.Health));
            last = annie.Health;
            slowed |= HasBuff150(annie, "LuluQSlow");
        }
        TestAssert.Equal(1, drops.Count, "one hit for the two lances: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("LuluQ", 1, 1) + Ap150(lulu, "LuluQ"), annie.SpellBlock), drops[0].Damage, 2.0, "the lance's damage");
        TestAssert.True(slowed, "slowed");
    }

    [Check("scripting.authored150-lulu-w-polymorphs-an-enemy-and-hastes-an-ally")]
    public static void LuluW()
    {
        using var match = new Match("Lulu", Team.Order, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(lulu.Position.X + 400.0, lulu.Position.Z);
        match.Runtime.Tick(0.5);
        TestAssert.True(Cast150(match, lulu, 1, annie.Position, annie), "Whimsy on Annie");
        var morphed = false;
        for (var i = 0; i < 30 && !morphed; i++) { match.Runtime.Tick(1.0 / 30.0); morphed = HasBuff150(annie, "LuluWTwo"); }
        TestAssert.True(morphed, "Annie is a critter");
        TestAssert.True(annie.ScriptCharacterData is { } model && model.SkinName.Equals("LuluSquill", StringComparison.OrdinalIgnoreCase), "she looks it");
        Drops150(match, annie, Effect150("LuluW", 3, 1) + 0.3);
        TestAssert.False(HasBuff150(annie, "LuluWTwo"), "for Effect3 seconds");
        TestAssert.True(annie.ScriptCharacterData is null, "and looks herself again");

        lulu.SpellCooldowns[1] = 0.0;
        var power = lulu.AbilityPower;
        TestAssert.True(Cast150(match, lulu, 1, lulu.Position, lulu), "Whimsy on Lulu");
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(lulu, "LuluWBuff"), "hasted");
        TestAssert.Near(power + Effect150("LuluW", 2, 1), lulu.AbilityPower, 0.5, "with Effect2 ability power");
    }

    [Check("scripting.authored150-lulu-e-shields-an-ally-or-hurts-an-enemy")]
    public static void LuluE()
    {
        using var match = new Match("Lulu", Team.Order, ally: true, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        var annie = match.Hero(1);
        var lee = match.Hero(2);
        annie.Position = new Position2(lulu.Position.X + 500.0, lulu.Position.Z);
        lee.Position = new Position2(lulu.Position.X, lulu.Position.Z + 400.0);
        match.Runtime.Tick(0.5);
        TestAssert.True(Cast150(match, lulu, 2, lee.Position, lee), "Help, Pix! on Lee Sin");
        match.Runtime.Tick(0.3);
        TestAssert.True(HasBuff150(lee, "LuluFaerieShield"), "shielded");
        TestAssert.True(HasBuff150(lee, "LuluFaerieAttackAid"), "Pix is with him");
        TestAssert.True(Dist150(Pix150(match)!.Position, lee.Position) < 250.0, "Pix jumped to him");

        lulu.SpellCooldowns[2] = 0.0;
        RealHealth150(match, annie);
        var before = annie.Health;
        // The damage lands with the cast.
        TestAssert.True(Cast150(match, lulu, 2, annie.Position, annie), "Help, Pix! on Annie");
        TestAssert.Near(Mitigated150(Effect150("LuluE", 4, 1) + Ap150(lulu, "LuluE", "Coefficient2"), annie.SpellBlock), before - annie.Health, 2.0,
            "Help, Pix!'s damage");
        TestAssert.False(HasBuff150(lee, "LuluFaerieAttackAid"), "Pix left Lee Sin");
        Drops150(match, annie, 1.5);
        TestAssert.True(Dist150(Pix150(match)!.Position, annie.Position) < 300.0, "Pix follows Annie");
        Drops150(match, annie, Effect150("LuluE", 1, 1));
        TestAssert.True(Dist150(Pix150(match)!.Position, lulu.Position) < 300.0, "then comes home");
    }

    [Check("scripting.authored150-lulu-r-grows-lifts-and-slows")]
    public static void LuluR()
    {
        using var match = new Match("Lulu", Team.Order, enemyChampion: "Annie");
        var lulu = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(lulu.Position.X + 200.0, lulu.Position.Z);
        match.Runtime.Tick(0.5);
        RealHealth150(match, lulu);
        var max = lulu.MaxHealth;
        TestAssert.True(Cast150(match, lulu, 3, lulu.Position, lulu), "Wild Growth on Lulu");
        var lifted = false;
        var slowed = false;
        for (var i = 0; i < 20; i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            lifted |= HasBuff150(annie, "LuluRBoom");
            slowed |= HasBuff150(annie, "LuluRSlow");
        }
        TestAssert.True(HasBuff150(lulu, "LuluR"), "Lulu grows");
        TestAssert.Near(max + Effect150("LuluR", 1, 1) + Ap150(lulu, "LuluR"), lulu.MaxHealth, 1.0, "with Effect1 more health");
        TestAssert.True(lifted, "Annie is knocked up");
        TestAssert.True(slowed, "and slowed");
        Drops150(match, annie, Effect150("LuluR", 4, 1) + 0.5);
        TestAssert.False(HasBuff150(lulu, "LuluR"), "for Effect4 seconds");
        TestAssert.Near(max, lulu.MaxHealth, 1.0, "the health goes back");
    }
}
