using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (23 December 2026): the hard bots' fights on the Crystal Scar ("hard@dominion", BotTuning.Firmer).</summary>
public static partial class BrainChecks
{
    [Check("brain.150-hard-bots-hold-an-even-fight-on-the-crystal-scar")]
    public static void HardBotsHoldAnEvenFightOnTheCrystalScar()
    {
        var set = BotTuning.BuiltIn();
        var scar = set["hard", BotTuning.ModeOf(GameMaps.CrystalScar, false)];
        var rift = set["hard", BotTuning.ModeOf(1, false)];

        TeamMind.Stance Alone(BotTuning tuning, double health)
        {
            var o = Lane(hp: 1.0, at: 5000);
            o.Map = GameMaps.CrystalScar;
            (o.Self.Unit.Health, o.Self.Unit.MaxHealth, o.Self.Unit.AttackDamage, o.Self.Unit.AttackPeriod) = (600, 600, 50, 1.0);
            var foe = Hero(77, 5500, health);
            foe.AttackPeriod = 1.0;
            o.Enemies.Add(foe);
            return Weighed(o, tuning).FightOf(o.Self.Unit.Id).Stance;
        }

        TestAssert.Equal(TeamMind.Stance.Engage, Alone(scar, 500), "it goes into an even fight");
        TestAssert.Equal(TeamMind.Stance.Even, Alone(rift, 500), "on the Rift it waits for better");
        TestAssert.Equal(TeamMind.Stance.Even, Alone(scar, 560), "a little behind, it holds its ground");
        TestAssert.Equal(TeamMind.Stance.Leave, Alone(rift, 560), "on the Rift it leaves");
        TestAssert.Equal(TeamMind.Stance.Leave, Alone(scar, 3000), "a lost fight is still left");
        TestAssert.Equal(BotTuning.Normal.TeamEngage, set["normal", "dominion"].TeamEngage, "the other difficulties keep their own numbers");
        TestAssert.Equal(BotTuning.Hard.TeamEngage, set["hard", "aram"].TeamEngage, "and so do the other modes");
    }
}
