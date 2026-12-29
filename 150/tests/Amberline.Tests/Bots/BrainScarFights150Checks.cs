using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (23 December 2026): the hard bots' fights on the Crystal Scar ("hard@dominion").</summary>
public static partial class BrainChecks
{
    [Check("brain.150-hard-bots-hold-an-even-fight-on-the-crystal-scar")]
    public static void HardBotsHoldAnEvenFightOnTheCrystalScar()
    {
        var set = BotTuning.BuiltIn();
        var scar = set["hard", BotTuning.ModeOf(GameMaps.CrystalScar, false)];
        var plain = BotTuning.Hard;

        TeamMind.Call Reads(BotTuning tuning, double health)
        {
            var o = Lane(hp: 1.0, at: 5000);
            o.Map = GameMaps.CrystalScar;
            (o.Self.Unit.Health, o.Self.Unit.MaxHealth, o.Self.Unit.AttackDamage, o.Self.Unit.AttackPeriod) = (600, 600, 50, 1.0);
            var foe = Hero(77, 5500, health);
            foe.AttackPeriod = 1.0;
            o.Enemies.Add(foe);
            return Weighed(o, tuning).FightOf(o.Self.Unit.Id);
        }
        TeamMind.Stance Alone(BotTuning tuning, double health) => Reads(tuning, health).Stance;

        TestAssert.Equal(TeamMind.Stance.Engage, Alone(scar, 500), "it goes into an even fight");
        TestAssert.Equal(TeamMind.Stance.Even, Alone(plain, 500), "without its numbers it waits for better");
        TestAssert.Equal(TeamMind.Stance.Even, Alone(scar, 560), "a little behind, it holds its ground");
        TestAssert.Equal(TeamMind.Stance.Leave, Alone(plain, 560), "without them it leaves");
        // The team no longer calls one bot off a fight it cannot win; its own head still does (UtilityBrain.MindFight, EvenOut).
        var lost = Reads(scar, 3000);
        TestAssert.True(lost.Stance == TeamMind.Stance.Even && lost.Edge < -scar.EvenOut, $"a lost fight is still left ({lost.Stance}, {lost.Edge:0.00})");
        TestAssert.Equal(BotTuning.Normal.TeamEngage, set["normal", "dominion"].TeamEngage, "the other difficulties keep their own numbers");
    }
}
