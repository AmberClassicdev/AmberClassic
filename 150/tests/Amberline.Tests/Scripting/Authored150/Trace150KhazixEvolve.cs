using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: what Kha'Zix's client is sent when he evolves each slot (for the comparison with Riot's replays).</summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("trace150.khazix-evolve")]
    public static void TraceKhazixEvolve()
    {
        using var match = new Match("Khazix", Team.Order, ally: true, enemyChampion: "Annie");
        var hero = match.Hero(0);
        hero.SkinId = TraceSkin150;
        hero.Level = 18;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = slot == 3 ? 3 : 5;
        match.Runtime.Tick(0.2); match.Clear();
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"), $"#hero {hero.NetId} Khazix order {hero.SkinId}\n");
        var module = (Amberline.Simulation.Spells.Bb.BbChampionModule)match.Runtime.Dependencies.ChampionDispatcher.FindModule("Khazix")!;
        foreach (var slot in new[] { 0, 1, 2, 3 })
        {
            module.OnRankUp(match.Runtime.Spells, hero, 3, hero.SpellRanks[3]);
            hero.EvolvePoints = Math.Max(hero.EvolvePoints, 1);
            match.Runtime.Tick(0.1); match.Runtime.Delivery.Flush(); Trace150(match);
            Dump150($"evolve slot {slot}: {match.Runtime.Spells.Evolve(hero, slot)}", []);
            Run150(match, 1.0, $"after evolving slot {slot}");
        }
    }
}
