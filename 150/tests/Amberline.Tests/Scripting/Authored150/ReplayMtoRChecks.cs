using Amberline.Core;

namespace Amberline.Tests;

/// <summary>The champions M to R against Riot's 1.0.0.150/151 server traffic (150/tools/replay/spellcompare.py).</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Riot never draws a spell record's hit effect on its own caster unless the record affects friends (Landslide 0 of 450 casts with
    // globalhit_orange_tar on Malphite; AspectOfTheCougar draws nidalee_transform on Nidalee twice per cast).
    [Check("authored150.replays-self-casts-draw-the-record-hit-effect-on-the-caster-only-when-it-affects-friends")]
    public static void SelfCastHitEffectOnTheCasterOnlyWithAffectFriends()
    {
        {
            var (match, malphite, annie) = Setup150("Malphite", 1200.0);
            using var _ = match;
            TestAssert.True(Cast150(match, malphite, 2, malphite.Position, malphite), "Landslide cast");
            var lines = new List<string>();
            for (var t = 0.0; t < 1.0; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
            TestAssert.True(lines.Any(l => l.Contains("Landslide_nova.troy")), "the nova is drawn: " + string.Join(" | ", lines));
            TestAssert.False(lines.Any(l => l.Contains("globalhit_orange_tar.troy")), "no hit flash on Malphite: " + string.Join(" | ", lines));
        }
        {
            var (match, nidalee, annie) = Setup150("Nidalee", 1200.0);
            using var _ = match;
            TestAssert.True(Cast150(match, nidalee, 3, nidalee.Position, nidalee), "Aspect of the Cougar cast");
            var lines = new List<string>();
            for (var t = 0.0; t < 0.5; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
            TestAssert.True(lines.Count(l => l.Contains("nidalee_transform.troy")) >= 2, "the script's and the record's transform: " + string.Join(" | ", lines));
        }
    }

    // Cull the Meek: the record's hit effect is a copy of Akali's akali_shadowSwipe_tar, which Riot never sent (0 in 174 casts); the impact is the
    // script's RenektonSliceDice_tar.
    [Check("authored150.replays-renekton-cull-the-meek-draws-its-own-impact-not-akalis")]
    public static void RenektonCleaveDrawsItsOwnImpact()
    {
        var (match, renekton, annie) = Setup150("Renekton", 200.0);
        using var _ = match;
        TestAssert.True(Cast150(match, renekton, 0, renekton.Position, renekton), "Cull the Meek cast");
        var lines = new List<string>();
        for (var t = 0.0; t < 1.0; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
        TestAssert.True(lines.Any(l => l.Contains("RenektonSliceDice_tar.troy")), "the impact on Annie: " + string.Join(" | ", lines));
        TestAssert.False(lines.Any(l => l.Contains("akali_shadowSwipe_tar.troy", StringComparison.OrdinalIgnoreCase)), "no Akali impact: " + string.Join(" | ", lines));
    }
}
