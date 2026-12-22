using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    /// <summary>The two Twisted Treelines (maps 4 and 10): three a side, two lanes, Vilemaw or the old Dragon, the altars of map 10. For now the shared lane plan.</summary>
    private void ReadTreeline(Observation o, List<UnitView> ours, List<LaneNow> lanes) => Assign(o, ours, lanes);
}
