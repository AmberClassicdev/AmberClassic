using Amberline.Core;
using Amberline.Network.Replication;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (server time, 22 December 2026). A team's sight asked about many units of one unchanged world, for the bots: the answers are
/// <see cref="VisibilityRules.RevealsEntity"/>'s own. A provider too far to reach the unit is left out before the full test, which drops
/// it for the same reason.
/// </summary>
internal sealed class TeamSightNow(WorldState world, IVisionEnvironment environment)
{
    private readonly List<VisionProvider> _near = new();

    /// <summary>Whether the team sees the unit, with the team's providers as they stand.</summary>
    public bool Sees(Team team, IReadOnlyList<VisionProvider> providers, Func<Position2, bool> revealsStealth, Entity unit) =>
        unit.Team == team || VisibilityRules.RevealsEntity(world, team, environment, Near(providers, unit.Position), revealsStealth, unit);

    // The full test, a building's too, drops a provider farther than its radius; a unit of margin keeps every provider it could keep.
    private List<VisionProvider> Near(IReadOnlyList<VisionProvider> providers, Position2 at)
    {
        _near.Clear();
        for (var index = 0; index < providers.Count; index++)
        {
            var provider = providers[index];
            var dx = provider.Position.X - at.X;
            var dz = provider.Position.Z - at.Z;
            var reach = provider.Radius + 1.0;
            if (dx * dx + dz * dz <= reach * reach) _near.Add(provider);
        }
        return _near;
    }
}
