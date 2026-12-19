using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Simulation.Maps;

namespace Amberline.Tests.Bots;

/// <summary>
/// NOT RETAIL (Amber Classic): the utility brain on the new Twisted Treeline (map 10), through the production composition: its bots take
/// the Shadow Altars of <see cref="TwistedTreelineScript"/> once they open at 2:00, and go back to their jobs once an altar is theirs.
/// </summary>
public static class TreelineAltarMatchChecks
{
    [Check("brain.tt-altars-match", Serial = true, TimeoutSeconds = 600)] // Serial: the match reads the process's map.
    public static void BotsTakeTheAltarsAfterTheUnlock()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            // Three Order bots (a jungler, top and bottom) against a person who stays in the Chaos fountain.
            SessionParticipantDefinition[] roster =
            [
                new(1, 0, "Person", "Annie", Team.Chaos),
                new(2, 1, "Warwick Bot", "Warwick", Team.Order, IsBot: true),
                new(3, 2, "Ashe Bot", "Ashe", Team.Order, IsBot: true),
                new(4, 3, "Ryze Bot", "Ryze", Team.Order, IsBot: true),
            ];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
                readySettleSeconds: 0.0, random: new SeededRandomSource(150), roster: roster, mapId: GameMaps.TwistedTreeline2012);
            runtime.World.Clock.SetVirtual(0.0);
            var session = runtime.Session;
            session.CreateWorld();
            TestAssert.True(session.Authenticate(1, session.BuildKeyCheck(1)) is not null, "authenticate");
            session.Spawn(1);
            TestAssert.True(session.MarkReady(1), "ready");
            session.RunSchedulers();
            TestAssert.True(session.Started, "the map 10 match starts");
            var script = (runtime.Dependencies.Simulation as ProductionSimulationDriver)?.MapScript?.Target as TwistedTreelineScript;
            TestAssert.True(script is not null, "map 10 runs TwistedTreelineScript");
            var bots = session.Participants.Where(seat => seat.IsBot).Select(seat => seat.Hero!).ToList();
            bool On(Entity hero, TwistedTreelineScript.AltarState altar) =>
                hero.Alive && MinimalDistance(hero.Position, altar.Position) <= TwistedTreelineScript.CaptureRadius;

            // Before 2:00 no bot waits on an altar (a jungler may cross one on its way: never 3 s on it).
            var start = runtime.Combat.CurrentTime;
            var onSince = new Dictionary<(uint, int), double>();
            var longest = 0.0;
            const double step = 1.0 / 30.0;
            double Now() => runtime.Combat.CurrentTime;
            void Watch()
            {
                foreach (var hero in bots)
                    for (var index = 0; index < script!.Altars.Count; index++)
                    {
                        var key = (hero.NetId, index);
                        if (!On(hero, script.Altars[index])) { onSince.Remove(key); continue; }
                        if (!onSince.TryGetValue(key, out var since)) onSince[key] = since = Now();
                        longest = Math.Max(longest, Now() - since);
                    }
            }
            while (Now() < TwistedTreelineScript.AltarUnlockSeconds - 0.5)
            {
                runtime.Tick(step);
                Watch();
                TestAssert.True(Now() - start < 400.0, "the clock runs");
            }
            TestAssert.True(longest < 3.0, $"no bot waits on an altar before 2:00 (longest {longest:0.0} s)");
            TestAssert.True(script!.Altars.All(altar => altar.Owner == Team.Neutral && altar.Captures == 0), "nothing taken before 2:00");

            // After 2:00: Order bots take the altars, each standing on one until it is theirs, then go back to their jobs (off the altar
            // within 15 s).
            var takers = new Dictionary<int, (Entity Hero, double At)>();
            var left = new HashSet<int>();
            var lingered = new List<string>();
            while (Now() < TwistedTreelineScript.AltarUnlockSeconds + 150.0 && !(takers.Count == 2 && left.Count == 2))
            {
                runtime.Tick(step);
                for (var index = 0; index < script.Altars.Count; index++)
                {
                    var altar = script.Altars[index];
                    if (altar.Owner != Team.Order) continue;
                    if (!takers.TryGetValue(index, out var taken))
                    {
                        // The capturer: the Order bot on it when it fell (the nearest one).
                        var hero = bots.Where(h => h.Alive).OrderBy(h => MinimalDistance(h.Position, altar.Position)).First();
                        takers[index] = taken = (hero, Now());
                        TestAssert.True(Now() >= TwistedTreelineScript.AltarUnlockSeconds + TwistedTreelineScript.CaptureSeconds - 0.5,
                            $"{altar.Name} taken after the unlock and 8 s on it ({Now():0.0} s)");
                        TestAssert.True(MinimalDistance(hero.Position, altar.Position) <= TwistedTreelineScript.CaptureRadius + 50.0,
                            $"{hero.ChampionName} stood on the {altar.Name} ({hero.Position.X:0}, {hero.Position.Z:0})");
                    }
                    var off = !taken.Hero.Alive || MinimalDistance(taken.Hero.Position, altar.Position) > TwistedTreelineScript.CaptureRadius + 150.0;
                    if (off) left.Add(index);
                    else if (!left.Contains(index) && Now() - taken.At > 15.0)
                        lingered.Add($"{taken.Hero.ChampionName} still on the {altar.Name} {Now() - taken.At:0.0} s after taking it");
                }
                if (lingered.Count > 0) break;
            }
            TestAssert.True(takers.Count >= 1, $"an Order bot takes an altar after the unlock (at {Now():0} s: " +
                string.Join(", ", bots.Select(hero => $"{hero.ChampionName} ({hero.Position.X:0}, {hero.Position.Z:0})")) + ")");
            TestAssert.True(lingered.Count == 0, string.Join("; ", lingered));
            TestAssert.True(takers.Keys.All(left.Contains), "each capturer goes back to its job after the capture");
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private static double MinimalDistance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}
