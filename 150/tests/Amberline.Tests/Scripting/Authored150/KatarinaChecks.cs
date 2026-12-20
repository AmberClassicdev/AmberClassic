using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>What the 1.0.0.150 client is sent for Katarina's written kit (the Sandstorm skin's effects, the clips Riot's server sent).</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static List<string> Steps150(Match match, double seconds)
    {
        var lines = new List<string>();
        for (var t = 0.0; t < seconds; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
        return lines;
    }

    [Check("scripting.authored150-katarina-sandstorm-effects-and-cast-clips")]
    public static void KatarinaSandstormEffectsAndCastClips()
    {
        foreach (var skin in new[] { 0, 6 })
        {
            using var match = new Match("Katarina", Team.Order, enemyChampion: "Annie");
            var katarina = match.Hero(0); var annie = match.Hero(1);
            katarina.SkinId = skin;
            for (var slot = 0; slot < 4; slot++) katarina.SpellRanks[slot] = Math.Max(1, katarina.SpellRanks[slot]);
            annie.Position = new Position2(katarina.Position.X + 450.0, katarina.Position.Z);
            match.Runtime.Tick(0.2); match.Clear();
            var sand = skin == 6 ? "_sand" : "";
            string Fx(string name) => "=" + name;
            Cast150(match, katarina, 0, annie.Position, annie);
            var q = string.Join("\n", Steps150(match, 1.5));
            TestAssert.True(q.Contains(skin == 6 ? Fx("katarina_bouncingBlades_tar_sand.troy") : Fx("katarina_bouncingBlades_tar.troy"), StringComparison.OrdinalIgnoreCase)
                && (skin != 6 || !q.Contains(Fx("katarina_bouncingBlades_tar.troy"), StringComparison.OrdinalIgnoreCase)), $"skin {skin} Q impact:\n{q}");
            Cast150(match, katarina, 2, annie.Position, annie);
            var e = string.Join("\n", Steps150(match, 1.0));
            TestAssert.True(e.Contains(skin == 6 ? "shadowStep_Sand_return" : "shadowStep_return", StringComparison.OrdinalIgnoreCase), $"skin {skin} E:\n{e}");
            Cast150(match, katarina, 1, katarina.Position);
            var w = string.Join("\n", Steps150(match, 1.0));
            TestAssert.True(w.Contains("PlayAnimation") && w.Contains("'spell2'") && w.Contains(Fx($"katarina_w_tar{sand}.troy"), StringComparison.OrdinalIgnoreCase),
                $"skin {skin} W clip and hit:\n{w}");
            Cast150(match, katarina, 3, katarina.Position);
            var r = string.Join("\n", Steps150(match, 3.0));
            TestAssert.True(!r.Contains("PlayAnimation") && r.Contains("=katarina_deathlotus_success.troy", StringComparison.OrdinalIgnoreCase),
                $"skin {skin} R: no clip from the server (1.0.0.150 replays), the success effect at the channel's end:\n{r}");
        }
    }

    [Check("scripting.authored150-instant-cast-records-play-their-clip")]
    public static void InstantCastRecordsPlayTheirClip()
    {
        // LuluW, LuluR and KhazixE are instant casts in the 150 records (SpellData Flags bit 2): the script plays the clip.
        using (var match = new Match("Lulu", Team.Order, enemyChampion: "Annie"))
        {
            var lulu = match.Hero(0);
            for (var slot = 0; slot < 4; slot++) lulu.SpellRanks[slot] = Math.Max(1, lulu.SpellRanks[slot]);
            match.Runtime.Tick(0.2); match.Clear();
            Cast150(match, lulu, 1, lulu.Position, lulu);
            var w = string.Join("\n", Steps150(match, 0.5));
            lulu.Mana = lulu.MaxMana;
            Cast150(match, lulu, 3, lulu.Position, lulu);
            var r = string.Join("\n", Steps150(match, 0.5));
            TestAssert.True(w.Contains("'Spell2'") && r.Contains("'Spell4'"), $"Lulu W:\n{w}\nLulu R:\n{r}");
        }
        using (var match = new Match("Khazix", Team.Order, enemyChampion: "Annie"))
        {
            var khazix = match.Hero(0);
            for (var slot = 0; slot < 4; slot++) khazix.SpellRanks[slot] = Math.Max(1, khazix.SpellRanks[slot]);
            match.Runtime.Tick(0.2); match.Clear();
            Cast150(match, khazix, 2, new Position2(khazix.Position.X + 500.0, khazix.Position.Z));
            var e = string.Join("\n", Steps150(match, 1.0));
            TestAssert.True(e.Contains("'Spell3'") && e.Contains("'Spell3_landing'"), $"Kha'Zix E:\n{e}");
        }
    }
}
