using System.Reflection;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests;

/// <summary>
/// No champion ends inside a Twisted Treeline nexus (map 10), whatever carries them: a walk, a blink, a dash, or a dash a script cuts while it
/// crosses the nexus. The blocked circle is ObjectCFG's PathfindingCollisionRadius (352.78 Order, 240.78 Chaos) at the .sco point; Riot's five
/// 1.0.0.151/152 Twisted Treeline replays never route a champion through a cell of the Chaos circle and do route them just outside it.
/// Runs on whichever movement engine the machine has: the player's EXE through exehost (production) or the fallback.
/// </summary>
public static class Map10NexusClipChecks
{
    [Check("map10.nobody-ends-inside-a-nexus", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void NobodyEndsInsideANexus()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            SessionParticipantDefinition[] roster = [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
                readySettleSeconds: 0.0, roster: roster, mapId: GameMaps.TwistedTreeline2012);
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var index = 0; index < roster.Length; index++)
            {
                var connection = 100L + index;
                TestAssert.True(runtime.Session.Authenticate(connection, runtime.Session.BuildKeyCheck(roster[index].PlayerId)) is not null, "authenticate");
                runtime.Session.Spawn(connection);
                TestAssert.True(runtime.Session.MarkReady(connection), "ready");
            }
            runtime.Session.RunSchedulers();
            var movement = runtime.Movement;
            var hero = runtime.Session.Participants[0].Hero!;
            var module = (BbChampionModule)runtime.Dependencies.ChampionDispatcher.FindModule("Annie")!;
            var moves = ((BbSpellHost)typeof(BbChampionModule).GetProperty("Host", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(module)!).Moves;
            const double step = 1.0 / 30.0;
            // The nexus turrets shoot the Order champion at the Chaos nexus: a dead one neither walks nor dashes and would prove nothing.
            void Run(int steps)
            {
                for (var i = 0; i < steps; i++)
                {
                    hero.Health = hero.MaxHealth;
                    runtime.Tick(step);
                    TestAssert.True(hero.Alive, "the champion under test is alive");
                }
            }
            // The order a move click gives (the wire order 2).
            void Click(Position2 point) => runtime.Spells.HeroOrders!.StartMove(hero, point);
            // No waves: the champion never dies here, so with the client's meshes in the data 54 enemy minions ended up surrounding it and it could
            // no longer walk round the nexus. What is under test is the nexus, not a crowd.
            runtime.Waves!.AutomaticSpawningEnabled = false;
            Run(30);
            foreach (var nexus in MapLayout.For(map10).Nexuses)
            {
                var nearest = double.PositiveInfinity;
                Position2 On(double angle, double radius) =>
                    new(nexus.Position.X + radius * Math.Cos(angle), nexus.Position.Z + radius * Math.Sin(angle));
                void Outside(string what, int k) => TestAssert.True(movement.Navigation.IsMovementWalkable(hero.Position),
                    $"{nexus.Name}, side {k}: {what} leaves the champion inside the nexus at {hero.Position}");
                // A walk may graze the corner of an edge cell (Riot's routes do: 320 units from the Order nexus, whose radius is 352.78); a cell
                // in is a clip. Where the champion is left standing, the cell itself must be floor.
                void Grazes(string what, int k)
                {
                    var distance = BbSpellHost.Distance(hero.Position, nexus.Position);
                    nearest = Math.Min(nearest, distance);
                    TestAssert.True(distance >= nexus.PathfindingRadius - movement.Navigation.CellSize,
                        $"{nexus.Name}, side {k}: {what} goes {nexus.PathfindingRadius - distance:F0} units into the nexus at {hero.Position}");
                }
                for (var k = 0; k < 12; k++)
                {
                    var angle = k * Math.PI / 6.0;
                    var start = movement.Navigation.ClosestSummonPlacement(On(angle, nexus.PathfindingRadius + 150.0), 65.0);
                    var across = On(angle + Math.PI, nexus.PathfindingRadius + 150.0);
                    void Reset() { hero.Position = start; hero.ForcedMove = null; movement.InstallStop(hero); movement.Teleported(hero); Run(1); }

                    Reset();
                    Click(nexus.Position);
                    for (var i = 0; i < 45; i++) { Run(1); Grazes("a walk to its centre", k); }
                    Outside("a walk to its centre", k);

                    // Through it: the route goes round and arrives (a wave in the way can make it a long way round).
                    Reset();
                    Click(across);
                    var goal = movement.Navigation.ClosestSummonPlacement(across, 65.0);
                    for (var i = 0; i < 600 && BbSpellHost.Distance(hero.Position, goal) > 60.0; i++) { Run(1); Grazes("a walk across it", k); }
                    TestAssert.True(BbSpellHost.Distance(hero.Position, goal) <= 150.0, $"{nexus.Name}, side {k}: the walk round it arrives (at {hero.Position}, goal {goal})");

                    Reset();
                    hero.Position = runtime.Spells.CorrectTeleportDestination(hero, nexus.Position, 400.0);
                    Outside("a blink to its centre", k);

                    Reset();
                    moves.Start(hero, nexus.Position, 1500.0, 0.0, BbQueryMode.FURTHEST_WITHIN_RANGE, false, false);
                    Run(20);
                    Outside("a dash to its centre", k);

                    Reset();
                    TestAssert.True(moves.Start(hero, across, 1500.0, 0.0, BbQueryMode.FURTHEST_WITHIN_RANGE, false, false) is not null, "the dash starts");
                    for (var i = 0; i < 40 && BbSpellHost.Distance(hero.Position, nexus.Position) > nexus.PathfindingRadius * 0.5; i++) Run(1);
                    TestAssert.True(BbSpellHost.Distance(hero.Position, nexus.Position) < nexus.PathfindingRadius, "the dash crosses the nexus");
                    moves.Stop(hero);
                    Run(3);
                    Outside("a dash cut over it", k);

                    // It is free again: it reaches the point it came from (a wave in the way can hold it for a while).
                    Click(start);
                    for (var i = 0; i < 600 && BbSpellHost.Distance(hero.Position, start) > 60.0; i++) { Run(1); Grazes("the walk after the cut", k); }
                    TestAssert.True(BbSpellHost.Distance(hero.Position, start) <= 150.0,
                        $"{nexus.Name}, side {k}: the champion walks back after the cut (at {hero.Position}, goal {start})");

                    // A point the client's routine bent into the circle, and one bent to floor behind it, go back where they were; a bend that
                    // stays outside is kept. This runs without the player's EXE.
                    float[] Path(params Position2[] points) => [.. points.SelectMany(p => new[] { (float)p.X, 0f, (float)p.Z })];
                    var turn = movement.Navigation.ClosestSummonPlacement(On(angle + 0.7, nexus.PathfindingRadius + 150.0), 65.0);
                    var end = movement.Navigation.ClosestSummonPlacement(On(angle + 1.4, nexus.PathfindingRadius + 150.0), 65.0);
                    var planned = Path(start, turn, end);
                    var into = Path(start, On(angle + 0.7, nexus.PathfindingRadius * 0.5), end);
                    var behind = Path(start, On(angle + 0.7 + Math.PI, nexus.PathfindingRadius + 150.0), end);
                    var beside = Path(start, new Position2(turn.X + 2.0, turn.Z + 2.0), end);
                    var kept = beside.ToArray();
                    TestAssert.True(movement.KeepBendOnFloor(planned, into, 1, start) == (true, false) && into.SequenceEqual(planned),
                        $"{nexus.Name}, side {k}: a point bent into the nexus goes back");
                    TestAssert.True(movement.KeepBendOnFloor(planned, behind, 1, start) == (true, false) && behind.SequenceEqual(planned),
                        $"{nexus.Name}, side {k}: a point bent behind the nexus goes back");
                    TestAssert.True(movement.KeepBendOnFloor(planned, beside, 1, start) == (false, true) && beside.SequenceEqual(kept),
                        $"{nexus.Name}, side {k}: a bend on floor stays");
                }
                TestAssert.True(nearest < nexus.PathfindingRadius + 80.0, $"{nexus.Name}: the walks reach the edge of the circle (nearest {nearest:F0})");
            }
        }
        finally { GameData.ConfigureDefault(GameDataPaths.Default); }
    }
}
