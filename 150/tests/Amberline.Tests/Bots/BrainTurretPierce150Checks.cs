using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

public static partial class BrainChecks
{
    [Check("brain.turret-pierces-armor")]
    public static void TurretPiercesArmor()
    {
        // The bots count a lane turret's shots as the server does (TurretRules: 30% of the armor pierced); a guardian's and a fountain's whole.
        var lane = Turret(900, Team.Chaos, 0);
        TestAssert.Near(lane.AttackDamage * 100.0 / 170.0, MinimalBrain.TurretShot(lane, 100), 1e-9, "a lane's turret pierces 30% of 100 armor");
        TestAssert.Near(lane.AttackDamage, MinimalBrain.TurretShot(lane, 0), 1e-9, "no armor");
        var guardian = Turret(901, Team.Chaos, 0);
        guardian.Guardian = true;
        TestAssert.Near(guardian.AttackDamage * 0.5, MinimalBrain.TurretShot(guardian, 100), 1e-9, "a capture point's guardian does not");
        var shrine = Turret(902, Team.Chaos, 0);
        shrine.Shrine = true;
        TestAssert.Near(shrine.AttackDamage * 0.5, MinimalBrain.TurretShot(shrine, 100), 1e-9, "nor a fountain's turret");

        // In the team's reading of a fight, too: under their turret an armored team loses more than under a guardian of the same damage.
        static TeamMind.Fighter Tank() => Fighting() with { Armor = 150 };
        var under = TeamMind.Judge([Tank()], [Fighting(), new TeamMind.Fighter { Turret = true, Health = 1e9, Physical = 250, Weight = 1.0 }]);
        var held = TeamMind.Judge([Tank()], [Fighting(), new TeamMind.Fighter { Turret = true, Guardian = true, Health = 1e9, Physical = 250, Weight = 1.0 }]);
        TestAssert.True(under < held, $"the turret's shots pierce ({under:0.00} under a turret, {held:0.00} under a guardian)");
    }
}
