using Amberline.Core;

namespace Amberline.Tests;

/// <summary>
/// The skins of 1.0.0.133-150 for the champions M to R and the effects the 1.0.0.150 stubs preload that the 132 scripts never drew, against
/// Riot's 1.0.0.150/151/152 server traffic (150/scripts/Patches: DarkBindingMissile, BlackShield, Landslide, UFSlash, RenektonReignOfTheTyrant,
/// RivenTriCleaveDamage, RumbleFlameThrowerSpray, PoppyValiantFighter ...).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private static List<string> RunLines150(Match match, double seconds)
    {
        var lines = new List<string>();
        for (var t = 0.0; t < seconds; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
        return lines;
    }

    private static bool Sent(List<string> lines, string effect) => lines.Any(l => l.Contains(effect, StringComparison.OrdinalIgnoreCase));

    [Check("authored150.skins-m-to-r-send-the-skin-variants-riot-sent")]
    public static void SkinsMtoRSendTheirVariants()
    {
        {
            var (match, morgana, annie) = Setup150("Morgana", 500.0);
            using var _ = match;
            morgana.SkinId = 4;
            TestAssert.True(Cast150(match, morgana, 0, annie.Position, annie), "Dark Binding cast");
            var lines = RunLines150(match, 1.5);
            TestAssert.True(Sent(lines, "Morgana_Blackthorn_DarkBinding_tar.troy"), "Blackthorn binding: " + string.Join(" | ", lines));
            TestAssert.False(Sent(lines, "=DarkBinding_tar.troy"), "not the base binding: " + string.Join(" | ", lines));
            TestAssert.True(Cast150(match, morgana, 2, morgana.Position, morgana), "Black Shield cast");
            lines = RunLines150(match, 0.5);
            TestAssert.True(Sent(lines, "Morgana_Blackthorn_Blackshield.troy"), "Blackthorn shield: " + string.Join(" | ", lines));
            TestAssert.False(Sent(lines, "=Global_Spellimmunity.troy"), "not the base shield: " + string.Join(" | ", lines));
        }
        {
            var (match, malphite, annie) = Setup150("Malphite", 200.0);
            using var _ = match;
            malphite.SkinId = 5;
            TestAssert.True(Cast150(match, malphite, 2, malphite.Position, malphite), "Landslide cast");
            var lines = RunLines150(match, 1.0);
            TestAssert.True(Sent(lines, "Malphite_Glacial_Landslide.troy"), "Glacial nova: " + string.Join(" | ", lines));
            TestAssert.False(Sent(lines, "=Landslide_nova.troy"), "not the base nova: " + string.Join(" | ", lines));
        }
        {
            var (match, renekton, annie) = Setup150("Renekton", 400.0);
            using var _ = match;
            renekton.SkinId = 4;
            TestAssert.True(Cast150(match, renekton, 3, renekton.Position, renekton), "Dominus cast");
            var lines = RunLines150(match, 1.0);
            TestAssert.True(Sent(lines, "RenektonDominus_RuneWars_transform.troy"), "Rune Wars transform: " + string.Join(" | ", lines));
        }
        {
            var (match, riven, annie) = Setup150("Riven", 200.0);
            using var _ = match;
            riven.SkinId = 3;
            TestAssert.True(Cast150(match, riven, 0, annie.Position, annie), "Broken Wings cast");
            var lines = RunLines150(match, 1.0);
            TestAssert.True(Sent(lines, "exile_bunny_Q_01_detonate.troy"), "Battle Bunny burst: " + string.Join(" | ", lines));
            TestAssert.False(Sent(lines, "=exile_Q_01_detonate.troy"), "not the base burst: " + string.Join(" | ", lines));
        }
    }

    // Flamespitter's burst on the units it burns (rumble_gun_unit_impact, 1.0.0.152 replays) and Poppy's Valiant Fighter particle when the
    // passive halves a hit: both preloaded by the 1.0.0.150 stubs, never drawn by the 132 scripts.
    [Check("authored150.rumble-flamespitter-burst-and-poppy-valiant-fighter-are-drawn")]
    public static void RumbleBurstAndPoppyValiantFighter()
    {
        {
            var (match, rumble, annie) = Setup150("Rumble", 250.0);
            using var _ = match;
            TestAssert.True(Cast150(match, rumble, 0, annie.Position), "Flamespitter cast");
            var lines = RunLines150(match, 1.5);
            TestAssert.True(Sent(lines, "rumble_gun_unit_impact.troy"), "burst on Annie: " + string.Join(" | ", lines));
        }
        {
            var (match, poppy, annie) = Setup150("Poppy", 300.0);
            using var _ = match;
            poppy.Health = 200;
            Attack150(match, 1, poppy);
            var lines = RunLines150(match, 2.0);
            TestAssert.True(Sent(lines, "PoppyValiantFighter_eff.troy"), "Valiant Fighter on Poppy: " + string.Join(" | ", lines));
        }
    }
}
