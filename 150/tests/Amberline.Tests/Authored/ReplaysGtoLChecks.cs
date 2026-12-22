using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. The G to L replay pass: patches that make the 1.0.0.132 scripts send what Riot's 1.0.0.150 server sent (Riot spectator
/// replays, 150/tools/replay/spellcompare.py). These checks read the scripts as the server loads them.
/// </summary>
public static class ReplaysGtoLChecks
{
    private static List<BbBlock> Blocks(string name)
    {
        var load = BbScriptLoader.Load(GameDataPaths.Default, $"Spells/{name}.luaobj");
        TestAssert.True(load.IsClean, $"{name} loads cleanly");
        return load.Script!.Walk().Select(entry => entry.Block).ToList();
    }

    private static IEnumerable<BbBlock> Creates(string name, string effect) =>
        Blocks(name).Where(block => block.Function == "BBSpellEffectCreate" && string.Equals(block.Text("EffectName"), effect, StringComparison.OrdinalIgnoreCase));

    [Check("authored150.replays-g-to-l-patches-apply")]
    public static void PatchesApply()
    {
        // Idol of Durand: both eyes on the gatekeeper's channel (150 replay: 4/4 casts).
        TestAssert.Equal(1, Creates("GalioIdolOfDurand", "galio_gatekeeper_ult_eyes.troy").Count(), "left eye");
        TestAssert.Equal(1, Creates("GalioIdolOfDurand", "galio_gatekeeper_ult_eyes_02.troy").Count(), "right eye");
        // Righteous Gust haste: the shipped red effect stays (the project owner, 20 December: effects Riot lost to a mistyped name are kept), sent
        // under its stem galio_windTunnel_speed_buf_team_red (GameData.ParticleStem).
        TestAssert.Equal(2, Creates("GalioRighteousGustHaste", "galio_windTunnel_speed_buf_team_red.tro").Count(), "the red haste effect stays");
        TestAssert.Equal(2, Creates("GalioRighteousGustHaste", "galio_windTunnel_speed_buf.troy").Count(), "the plain one stays");
        // Spirit Bond on an enemy: the sound takes Karma's team, which this script keeps in TeamOfOwner.
        var sounds = Creates("KarmaSpiritBondC", "KarmaSpiritBondSoundGreen.troy").ToList();
        TestAssert.Equal(2, sounds.Count);
        TestAssert.True(sounds.All(block => block.Text("FOWTeamOverrideVar") == "TeamOfOwner"), "the sound's own team is Karma's");
        // Eclipse: Spell2_open at the cast, Spell2_close when the barrier ends, neither locked (151 replays: 106 of each).
        foreach (var clip in new[] { "Spell2_open", "Spell2_close" })
        {
            var plays = Blocks("LeonaSolarBarrier").Where(block => block.Function == "BBPlayAnimation" && block.Text("AnimationName") == clip).ToList();
            TestAssert.Equal(1, plays.Count, $"one {clip}");
            TestAssert.True(plays.All(block => block.Param("Lock") is BbValue.Bool { Value: false }), $"{clip} is not locked");
        }
        // Final Spark: the beam's middle is seen by a team that sees the beam, not only its exact point.
        TestAssert.Equal(1650.0, Creates("LuxMaliceCannon", "LuxMaliceCannon_beammiddle.troy").Single().Number("FOWVisibilityRadius"));
    }
}
