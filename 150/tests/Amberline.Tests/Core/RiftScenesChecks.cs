using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Neutral;

namespace Amberline.Tests.Core;

/// <summary>
/// NOT RETAIL (owner's request of 22 December 2026): Summoner's Rift in autumn (LEVELS/Map2) and in winter (LEVELS/Map6) on the 1.0.0.150 line. The
/// folders come from 150/tools/maps/build_rift_pack.py: 1.0.0.132's scenes with 1.0.0.150's Map1 rules, so these checks compare each map with the
/// client's own Summoner's Rift. A data folder without them (the client does not ship them) has nothing to compare and says so.
/// </summary>
public static class RiftScenesChecks
{
    /// <summary>The two scenes the tests' game data has.</summary>
    internal static IEnumerable<int> Present()
    {
        foreach (var map in new[] { GameMaps.Harrowing, GameMaps.Winter })
            if (File.Exists(MapDefinitions.NavigationGridPath(GameDataPaths.Default.ForMap(map)))) yield return map;
            else Console.WriteLine($"LEVELS/{GameDataPaths.MapFolder(map)} is not in this game data: not checked");
    }

    [Check("maps.autumn-and-winter-play-as-summoners-rift")]
    public static void TheyAreSummonersRift()
    {
        foreach (var map in new[] { 1, 2, 6 }) TestAssert.True(GameMaps.IsRift(map) && GameMaps.IsSupported(map), $"map {map} is Summoner's Rift");
        foreach (var map in new[] { 3, 4, 8, 10 }) TestAssert.False(GameMaps.IsRift(map), $"map {map} is not");
        TestAssert.Equal(new[] { 0, 1, 2, 0, 0 }, new[] { 1, 2, 6, 8, 10 }.Select(GameMaps.LaneMinionSkinOf).ToArray(), "the lane minions' skin of each map");
        foreach (var map in new[] { 5, 7, 9 }) TestAssert.False(GameMaps.IsSupported(map), $"map {map} is still refused");
    }

    [Check("maps.autumn-and-winter-read-summoners-rift-rules")]
    public static void TheirRuleFilesAreMapOnes()
    {
        var map1 = GameDataPaths.Default.ForMap(GameMaps.Normal);
        var rift = MapLayout.For(map1);
        var constants = new GameData(map1).LevelConstants.Values;
        var camps = NeutralDefinitions.CampsFor(map1);
        var map1Grid = NavigationGrid.Load(map1, new NavigationGridSettings { Turrets = rift.Turrets, Structures = rift.StructureStamps });
        foreach (var map in Present())
        {
            var paths = GameDataPaths.Default.ForMap(map);
            // The scene keeps its music, its ambience and its camera bounds; every other constant is Map1's.
            string[] own = ["aud_FMODMusicCueID", "aud_FMODAmbientEvent", "cam_MaxX", "cam_MaxY"];
            var values = new GameData(paths).LevelConstants.Values;
            var differing = constants.Keys.Union(values.Keys).Where(key => !own.Contains(key, StringComparer.OrdinalIgnoreCase) &&
                !(constants.TryGetValue(key, out var a) && values.TryGetValue(key, out var b) && a.Equals(b))).ToArray();
            TestAssert.Equal("", string.Join(", ", differing), $"map {map}'s constants that are not Map1's");

            var mapCamps = NeutralDefinitions.CampsFor(paths);
            TestAssert.Equal(string.Join(",", camps.Keys.Order()), string.Join(",", mapCamps.Keys.Order()), $"map {map} has Map1's camps");

            var layout = MapLayout.For(paths);
            TestAssert.Equal(string.Join(",", rift.Turrets.Select(turret => turret.Name)), string.Join(",", layout.Turrets.Select(turret => turret.Name)),
                $"map {map} has Map1's turrets");
            foreach (var (name, tier) in rift.TurretTiers) TestAssert.Equal(tier, layout.TurretTiers[name], $"map {map} {name}'s tier");
            TestAssert.Equal(string.Join(",", rift.Lanes), string.Join(",", layout.Lanes), $"map {map}'s lanes");

            // On its own grid, every lane node is walkable and every leg has a path.
            var grid = NavigationGrid.Load(paths, new NavigationGridSettings { Turrets = layout.Turrets, Structures = layout.StructureStamps });
            foreach (var lane in layout.Lanes)
            {
                var spine = layout.LanePaths[lane];
                TestAssert.Equal(rift.LanePaths[lane].Count, spine.Count, $"map {map} lane {lane}'s nodes");
                var at = spine[0];
                for (var index = 1; index < spine.Count; index++)
                {
                    var interior = index < spine.Count - 1;
                    if (interior) TestAssert.True(grid.IsPathingWalkable(spine[index]), $"map {map} lane {lane} node {index} is walkable");
                    var node = interior ? grid.ProjectToPathingFloor(spine[index]) : spine[index];
                    TestAssert.True(grid.FindPath(at, node).Count > 0, $"map {map} lane {lane} leg {index} has a path");
                    at = node;
                }
            }

            // Every camp, at Map1's positions, stands on this map's floor as it does on Map1's (some monsters stand a little inside a wall there
            // too, by Riot's own positions) and can be walked to from the fountain.
            var jungle = new JungleScheduler(new WorldState(), new GameData(paths), navigation: grid);
            jungle.Start();
            jungle.Tick(1000.0);
            TestAssert.Equal(string.Join(",", camps.Keys.Order()), string.Join(",", jungle.Members.Values.Select(member => member.CampId).Distinct().Order()),
                $"map {map} spawns every camp");
            foreach (var member in jungle.Members.Values)
            {
                var home = new Position2(member.Home.X, member.Home.Z);
                var label = $"map {map} camp {member.CampId} {member.Name} ({home.X:0}, {home.Z:0})";
                var (here, there) = (Distance(home, grid.ProjectToPathingFloor(home)), Distance(home, map1Grid.ProjectToPathingFloor(home)));
                Console.WriteLine($"{label}: floor {here:0.0} away (Map1 {there:0.0}), height {grid.HeightAt(home):0.0} (Map1 {map1Grid.HeightAt(home):0.0})");
                TestAssert.Near(there, here, 1.0, label + " is as far from the walkable floor as on Map1");
                TestAssert.Near(map1Grid.HeightAt(home), grid.HeightAt(home), 1.0, label + " stands at Map1's height");
                TestAssert.True(grid.FindPath(layout.TeamSpawn(Team.Order), home).Count > 0, label + " can be reached");
            }
        }
    }

    // Serial: a match on a map makes it the process's map (Program.cs, GameData.ConfigureDefault).
    [Check("maps.autumn-and-winter-matches-start-with-their-minions", Serial = true, TimeoutSeconds = 300)]
    public static void AMatchStartsOnEach()
    {
        foreach (var map in Present())
        {
            var paths = GameDataPaths.Default.ForMap(map);
            GameData.ConfigureDefault(paths);
            try
            {
                TestAssert.Equal(map, BitConverter.ToInt32(LoadingPackets.SynchVersionS2C(mapId: map).Plaintext.Span.Slice(6, 4)), "SynchVersion carries the map");
                SessionParticipantDefinition[] roster = [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
                using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(paths), GameData.Default, readySettleSeconds: 0.0, roster: roster, mapId: map);
                runtime.World.Clock.SetVirtual(0.0);
                runtime.Session.AfkTrackingDisabled = true;
                foreach (var id in new[] { 1L, 2L })
                {
                    TestAssert.True(runtime.Session.Authenticate(id, runtime.Session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
                    runtime.Session.Spawn(id);
                    TestAssert.True(runtime.Session.MarkReady(id), "ready");
                }
                runtime.Session.RunSchedulers();
                TestAssert.True(runtime.Session.Started, $"the map {map} match starts");
                TestAssert.Equal(MapDefinitions.Turrets.Count, runtime.Waves!.LevelScript!.LevelTurrets.Count, $"map {map}'s LevelScript creates every turret");
                List<Entity> minions = [];
                for (var time = 0.0; time < 150.0 && minions.Count == 0; time += 0.25)
                {
                    runtime.Tick(0.25);
                    minions = runtime.World.Entities.Values.Where(unit => unit.MinionLane is not null).ToList();
                }
                TestAssert.True(minions.Count > 0, $"map {map}'s first wave spawns");
                TestAssert.True(minions.All(minion => minion.SkinId == GameMaps.LaneMinionSkinOf(map)), $"map {map}'s lane minions wear its skin");

                // Riot's recorded turret cadence (AttackTimer150) is a Summoner's Rift record: these two maps take it as Map1 does.
                var turret = runtime.World.Entities.Values.First(unit => unit.UnitType == UnitType.Turret && MapDefinitions.Layout.TurretTiers.ContainsKey(unit.Name));
                TestAssert.True(AttackTimer150.Period(turret, turret.AttackPeriod, runtime.World) != turret.AttackPeriod, $"map {map}'s turrets keep the recorded cadence");
            }
            finally { GameData.ConfigureDefault(GameDataPaths.Default.ForMap(GameMaps.Normal)); }
        }
    }

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}
