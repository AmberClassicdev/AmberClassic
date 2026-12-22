using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    /// <summary>The Proving Grounds (ARAM): one lane, no recall, no camp but the health relics. For now the shared lane plan.</summary>
    private void ReadAbyss(Observation o, List<UnitView> ours, List<LaneNow> lanes) => Assign(o, ours, lanes);
}
