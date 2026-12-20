using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: a plain run of any champion for the comparison with Riot's replays (150/tools/replay/spellcompare.py).</summary>
public static partial class ChampionLiveRegressionChecks
{
    // TRACE150_CHAMPION=<name> (character folder name, e.g. MonkeyKing), TRACE150_GAP=<distance to Annie, default 450>.
    // Attacks, then each slot cast twice on Annie (cooldown and mana refilled), then each slot cast on the champion itself.
    [Check("trace150.any")]
    public static void TraceAny()
    {
        var champion = Environment.GetEnvironmentVariable("TRACE150_CHAMPION");
        if (string.IsNullOrEmpty(champion)) { Console.WriteLine("TRACE150_CHAMPION is not set"); return; }
        var gap = double.TryParse(Environment.GetEnvironmentVariable("TRACE150_GAP"), System.Globalization.CultureInfo.InvariantCulture, out var g) ? g : 450.0;
        var (match, hero, annie) = Setup150(champion, gap);
        using var _ = match;
        // Who is who for spellcompare.py (a trace starts after CreateHero).
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"), $"#hero {hero.NetId} {champion}\n#hero {annie.NetId} Annie\n");
        void Place() { annie.Health = annie.MaxHealth; annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z); }
        void Refill() { hero.Mana = hero.MaxMana; for (var s = 0; s < 4; s++) hero.SpellCooldowns[s] = 0; }
        Place();
        Attack150(match, 0, annie); Run150(match, 3.0, champion + " attacks");
        for (var slot = 0; slot < 4; slot++)
        {
            for (var round = 1; round <= 2; round++)
            {
                Place(); Refill();
                Cast150(match, hero, slot, annie.Position, annie); Run150(match, 3.0, $"{champion} slot {slot} on Annie ({round})");
            }
        }
        for (var slot = 0; slot < 4; slot++)
        {
            Place(); Refill();
            Cast150(match, hero, slot, hero.Position, hero); Run150(match, 3.0, $"{champion} slot {slot} on itself");
        }
        Place(); Attack150(match, 0, annie); Run150(match, 3.0, champion + " attacks after the spells");
    }
}
