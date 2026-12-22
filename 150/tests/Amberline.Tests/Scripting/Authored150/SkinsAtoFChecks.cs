using Amberline.Core;

namespace Amberline.Tests;

/// <summary>
/// The skin effects the 1.0.0.150 stubs preload for the champions A to F and that our scripts did not draw: Soul Reaver Draven's impacts, Mythic
/// Cassiopeia's Noxious Blast, Battlecast Prime Cho'Gath's respawn and level lines.
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("authored150.skins-a-to-f-send-the-preloaded-variants")]
    public static void SkinsAtoFSendTheirVariants()
    {
        foreach (var skin in new[] { 0, 1 })
        {
            var (match, draven, annie) = Setup150("Draven", 400.0);
            using var _ = match;
            draven.SkinId = skin;
            var lines = new List<string>();
            Attack150(match, 0, annie); lines.AddRange(RunLines150(match, 1.2));
            TestAssert.True(Cast150(match, draven, 2, annie.Position), "Stand Aside cast"); lines.AddRange(RunLines150(match, 1.2));
            TestAssert.True(Cast150(match, draven, 0, draven.Position, draven), "Spinning Axe cast");
            Attack150(match, 0, annie); lines.AddRange(RunLines150(match, 1.5));
            TestAssert.True(Cast150(match, draven, 3, annie.Position), "Whirling Death cast"); lines.AddRange(RunLines150(match, 1.5));
            foreach (var hit in new[] { "basicattack", "e", "q", "r" })
            {
                TestAssert.True(Sent(lines, $"=draven_{hit}_tar_shadow.troy") == (skin == 1), $"skin {skin} {hit}, shadow: " + string.Join(" | ", lines));
                // Whirling Death draws the base impact once more, whatever the skin; so does an axe caught during the windup (DravenAttackP_RQ).
                var twice = hit == "r" || hit == "q" && lines.Any(line => line.Contains("DravenAttackP_RQ", StringComparison.Ordinal));
                TestAssert.True(Sent(lines, $"=draven_{hit}_tar.troy") == (skin == 0 || twice), $"skin {skin} {hit}, base: " + string.Join(" | ", lines));
            }
        }
        foreach (var skin in new[] { 0, 3 })
        {
            var (match, cassiopeia, annie) = Setup150("Cassiopeia", 500.0);
            using var _ = match;
            cassiopeia.SkinId = skin;
            TestAssert.True(Cast150(match, cassiopeia, 0, annie.Position), "Noxious Blast cast");
            var lines = RunLines150(match, 1.2);
            TestAssert.True(Sent(lines, "=greek_CassNoxiousSnakePlane_green.troy") == (skin == 3), $"skin {skin}, mythic: " + string.Join(" | ", lines));
            TestAssert.True(Sent(lines, "=CassNoxiousSnakePlane_green.troy") == (skin == 0), $"skin {skin}, base: " + string.Join(" | ", lines));
        }
        foreach (var skin in new[] { 0, 5 })
        {
            var (match, chogath, annie) = Setup150("Chogath", 3000.0);
            using var _ = match;
            chogath.SkinId = skin;
            foreach (var level in new[] { 5, 6, 11, 15, 18 })
            {
                chogath.Experience = match.Runtime.Combat.ExperienceThreshold(level) - 0.5;
                match.Runtime.Combat.AwardHeroProgress(chogath, experience: 1.0);
                TestAssert.Equal(level, chogath.Level, "the level given");
                var said = RunLines150(match, 0.3);
                TestAssert.True(Sent(said, $"=Chogath_Battlecast_audio_level{level}.troy") == (skin == 5 && level > 5), $"skin {skin} level {level}: " + string.Join(" | ", said));
            }
            chogath.Alive = false;
            chogath.Health = 0.0;
            match.Runtime.Combat.ScheduleRespawn(chogath);
            var lines = new List<string>();
            for (var t = 0; t < 90 && !chogath.Alive; t++) lines.AddRange(RunLines150(match, 1.0));
            TestAssert.True(chogath.Alive, "Cho'Gath is back alive");
            TestAssert.True(Sent(lines, "=Chogath_Battlecast_audio_revive.troy") == (skin == 5), $"skin {skin} respawn: " + string.Join(" | ", lines.TakeLast(20)));
        }
    }
}
