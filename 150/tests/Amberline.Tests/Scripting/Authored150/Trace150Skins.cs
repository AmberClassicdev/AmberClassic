using Amberline.Core;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: Nautilus, Rengar, Hecarim and Darius casting, to read which effects and animations their written scripts send
/// (TRACE150_SKIN picks the skin; output in %TEMP%/trace150.txt and trace150.wire, see Trace150.cs).</summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("trace150.nautilus")]
    public static void TraceNautilus()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0); var annie = match.Hero(1);
        nautilus.SkinId = TraceSkin150;
        for (var slot = 0; slot < 3; slot++) nautilus.SpellRanks[slot] = Math.Max(1, nautilus.SpellRanks[slot]);
        annie.Position = new Position2(nautilus.Position.X + 500.0, nautilus.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, nautilus, 0, new Position2(nautilus.Position.X, nautilus.Position.Z + 900.0)); Run150(match, 1.8, "Nautilus Q, miss");
        nautilus.SpellCooldowns[0] = 0;
        Cast150(match, nautilus, 0, annie.Position); Run150(match, 1.8, "Nautilus Q on Annie");
        Cast150(match, nautilus, 1, nautilus.Position); Run150(match, 0.3, "Nautilus W");
        annie.Position = new Position2(nautilus.Position.X + 120.0, nautilus.Position.Z);
        Attack150(match, 0, annie); Run150(match, 2.5, "Nautilus attacks with the shield (passive root, W burn)");
        Cast150(match, nautilus, 2, nautilus.Position); Run150(match, 1.5, "Nautilus E");
    }

    [Check("trace150.hecarim-darius")]
    public static void TraceHecarimDarius()
    {
        using (var match = new Match("Hecarim", Team.Order, enemyChampion: "Annie"))
        {
            var hecarim = match.Hero(0); var annie = match.Hero(1);
            hecarim.SkinId = TraceSkin150;
            hecarim.SpellRanks[0] = Math.Max(1, hecarim.SpellRanks[0]);
            annie.Position = new Position2(hecarim.Position.X + 200.0, hecarim.Position.Z);
            match.Runtime.Tick(0.2); match.Clear();
            Cast150(match, hecarim, 0, hecarim.Position); Run150(match, 1.0, "Hecarim Q 1");
            hecarim.SpellCooldowns[0] = 0;
            Cast150(match, hecarim, 0, hecarim.Position); Run150(match, 1.0, "Hecarim Q 2 (weapon glow)");
        }
        using (var match = new Match("Darius", Team.Order, enemyChampion: "Annie"))
        {
            var darius = match.Hero(0); var annie = match.Hero(1);
            darius.SkinId = TraceSkin150;
            for (var slot = 0; slot < 3; slot++) darius.SpellRanks[slot] = Math.Max(1, darius.SpellRanks[slot]);
            annie.Position = new Position2(darius.Position.X + 350.0, darius.Position.Z);
            match.Runtime.Tick(0.2); match.Clear();
            Cast150(match, darius, 0, darius.Position); Run150(match, 1.0, "Darius Q");
            Cast150(match, darius, 2, annie.Position); Run150(match, 1.5, "Darius E");
            Cast150(match, darius, 1, darius.Position); Run150(match, 0.5, "Darius W");
            Attack150(match, 0, annie); Run150(match, 1.5, "Darius W attack");
        }
    }

    [Check("trace150.rengar-ferocity-and-hunt")]
    public static void TraceRengarFerocityAndHunt()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0); var annie = match.Hero(1);
        rengar.SkinId = TraceSkin150;
        for (var slot = 0; slot < 4; slot++) rengar.SpellRanks[slot] = Math.Max(1, rengar.SpellRanks[slot]);
        annie.Position = new Position2(rengar.Position.X + 600.0, rengar.Position.Z);
        rengar.Mana = 5.0; match.Runtime.Tick(0.2); match.Clear();
        Run150(match, 0.5, "Rengar at five Ferocity");
        Cast150(match, rengar, 1, rengar.Position); Run150(match, 0.5, "Rengar empowered W spends it");
        Cast150(match, rengar, 3, rengar.Position);
        var hunted = new List<string>();
        for (var t = 0.0; t < 2.0; t += 1.0 / 30.0)
        {
            match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush();
            hunted.AddRange(Trace150(match, 1, clear: false).Where(l => l.Contains("FXCreateGroup") || l.Contains("FXKill")));
            match.Clear();
        }
        Dump150("Rengar R, what the hunted Annie (seat 1) is sent", hunted);
    }
}
