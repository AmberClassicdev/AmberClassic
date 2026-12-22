using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

/// <summary>The 1.0.0.132 client's cap on a loaded missile speed (GameData.Line.cs).</summary>
public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// The client keeps every missile speed within 0 to 5000 as it loads a spell record: Hate Spike's bolt ships 10000 and flies at 5000. The
    /// recorded hits wait one server step past 165 units (212 of 234), none under it (167 of 171).
    /// </summary>
    [Check("spells-hate-spike-bolt-flies-at-the-client-speed-cap")]
    public static void HateSpikeSpeedCap()
    {
        TestAssert.Equal(5000.0, Amberline.Data.GameData.Default.Spell("HateSpikeMissile").MissileSpeed, "the loaded speed");
        int StepsTo(double distance)
        {
            using var match = new Match("Evelynn", Team.Order);
            match.Hero(1).Position = new Position2(match.Hero(0).Position.X + distance, 7000);
            var health = match.Hero(1).Health;
            match.Cast(0, 0, match.Hero(0));
            for (var step = 0; step < 30; step++)
            {
                if (match.Hero(1).Health < health) return step;
                match.Runtime.Tick(1.0 / 30.0);
            }
            return -1;
        }
        var (near, far) = (StepsTo(120.0), StepsTo(280.0));
        TestAssert.True(near >= 0 && far == near + 1, $"280 units take one server step more than 120 (steps {near} and {far})");
    }
}
