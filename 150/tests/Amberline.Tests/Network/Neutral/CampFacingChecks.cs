using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Neutral;

namespace Amberline.Tests.Network.Neutral;

/// <summary>
/// 1.0.0.150 line: the camp facing check of the 132 line's HarrowingUrfCampChecks, without its Urf checks: the autumn rift of this line has
/// Summoner's Rift's camps. Summoner's Rift, LEVELS/Map4's camps and, where the game data has them, the autumn and winter rifts' are read.
/// </summary>
public static class CampFacingChecks
{
    // Batch 672 (owner, 3 November 2026: the Ghost of Urf "spins in place, continuously"). The client's 0x66 handler (the client case 0x66,
    // -) takes the spawn facing as normalize(face point (+0x22) - position (+0x0a)) in 3D, falls back to (0, 0, 1) only when the
    // two points are exactly equal, and stores it as the unit's target facing. The
    // per-frame turn yaws a standing unit toward that target and never reaches a vertical one, so a face point straight above or
    // below the position spins the unit for ever; the 0xC2 stop (SetStoppedPosition) sets only the matrix, not the target.
    // Camp 13's script puts its spawn and face point on the same Make3DPoint(2532.0, 44.4, 9940.0); batch 588 grounded the spawn Y only.
    [Check("neutral.camp-spawn-facing-is-never-vertical")]
    public static void CampSpawnFacingIsNeverVertical()
    {
        var failures = new List<string>();
        foreach (var map in new[] { GameMaps.Normal, GameMaps.TwistedTreeline }.Concat(Core.RiftScenesChecks.Present()))
        {
            var paths = GameDataPaths.Default.ForMap(map);
            var jungle = new JungleScheduler(new WorldState(), new GameData(paths), navigation: NavigationGrid.Load(paths));
            jungle.Start();
            jungle.Tick(1000.0);
            TestAssert.True(jungle.Members.Count > 0, $"map {map} spawns its camps");
            foreach (var member in jungle.Members.Values)
            {
                // The wire's float32 points, as the client subtracts them.
                var dx = (float)member.FacePosition.X - (float)member.Home.X;
                var dy = (float)member.FacePosition.Y - (float)member.Home.Y;
                var dz = (float)member.FacePosition.Z - (float)member.Home.Z;
                if ((dx != 0f || dy != 0f || dz != 0f) && dx == 0f && dz == 0f)
                    failures.Add($"map {map} {member.Name} camp {member.CampId}: face - home = (0, {dy}, 0)");
            }
        }
        TestAssert.True(failures.Count == 0, $"a camp's 0x66 face point is straight above or below it: {string.Join("; ", failures)}");
    }

    // Batch 672 reproduction (brief step 2): everything a map 2 match sends the Order client over the ghost's first 30 s, with a default-skin
    // Warwick (the 126 appear branch) and an Urf-skin Warwick (the 126 slap branch) by the grave. 132: no ghost, so no creation, no route and no
    // facing of his reach the client; the facing of every camp that does spawn is neutral.camp-spawn-facing-is-never-vertical's.
}
