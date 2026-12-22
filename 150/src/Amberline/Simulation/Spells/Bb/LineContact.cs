using Amberline.Core;
using Amberline.Simulation.Combat;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// 1.0.0.150: which units a line missile meets on a step. A unit is met when the head reaches the projection of the unit's centre on the line and
/// the centre is no farther from the line than <c>LineWidth</c> plus the unit's radius (<see cref="HitRadius"/>).
/// <para>
/// Measured on Riot's 150 and 151 replays (82 files). Across: Glitterlance hits minions to 108 for 108 and first misses at 118, Command: Attack 123
/// for 128 with a first miss at 129. Along: every hit falls on the step whose head passes the centre, none of about 120 units standing past the
/// end of a line was hit however near, and practically none behind its start. The server took the round front of a circle of that width before: a
/// unit was hit up to 185 units ahead of the head and past the end of the range.
/// </para>
/// <para>
/// Reconstruction: a unit that walks towards the missile can be ahead of the head at the end of one step and behind it at the end of the next, with
/// no step that spans it. Riot's lines miss no more units walking towards them than away (5 against 7 per cent of the minions), so a unit that was
/// ahead is met when it is found no more than <see cref="WalkBack"/> behind the step.
/// </para>
/// </summary>
internal sealed class LineContact
{
    /// <summary>How far a unit can go in one step (1/30 s at 1500 a second), so that a blink past the missile is not a contact.</summary>
    private const double WalkBack = 50.0;
    private const double Rounding = 1e-3;

    private HashSet<uint> _ahead = new();

    /// <summary>The line turned back: a unit that was past its end is behind the return, not a unit that walked past the head.</summary>
    public void Turn() => _ahead.Clear();

    /// <summary>
    /// The units met between <paramref name="start"/> and <paramref name="end"/>, in the order the head reaches them, each with its distance from
    /// <paramref name="start"/> along the line. Called once a step.
    /// </summary>
    public IReadOnlyList<(Entity Unit, double Along)> Met(IEnumerable<Entity> units, Position2 start, Position2 end, double width, Func<Entity, bool> admits)
    {
        var dx = end.X - start.X;
        var dz = end.Z - start.Z;
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length <= 1e-9) return Array.Empty<(Entity, double)>();
        var ahead = new HashSet<uint>();
        var met = new List<(Entity Unit, double Along)>();
        foreach (var unit in units)
        {
            var ux = unit.Position.X - start.X;
            var uz = unit.Position.Z - start.Z;
            var along = (ux * dx + uz * dz) / length;
            if (along > length + Rounding)
            {
                ahead.Add(unit.NetId);
                continue;
            }
            if (along < (_ahead.Contains(unit.NetId) ? -WalkBack : -Rounding)) continue;
            if (Math.Abs(ux * dz - uz * dx) / length > width + HitRadius.Of(unit) || !admits(unit)) continue;
            met.Add((unit, along));
        }
        _ahead = ahead;
        return met.OrderBy(item => item.Along).ThenBy(item => item.Unit.NetId).ToArray();
    }
}
