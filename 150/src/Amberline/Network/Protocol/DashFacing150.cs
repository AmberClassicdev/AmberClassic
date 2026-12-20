using System.Runtime.CompilerServices;
using Amberline.Core;

namespace Amberline.Network.Protocol;

/// <summary>
/// The facing flag of a script dash (<c>BBMove</c> / <c>BBMoveAway</c> / <c>BBMoveToUnit</c> with <c>MovementOrdersFacing</c>
/// KEEP_CURRENT_FACING), kept beside the shared <see cref="ForcedMoveState"/> so an observer who first sees the unit mid-dash gets the same
/// flag as the dash packet (<see cref="VisionPackets.Dash"/>). 1.0.0.150 only: host/ (shared with 132) is left as it is.
/// </summary>
public static class DashFacing150
{
    private static readonly ConditionalWeakTable<ForcedMoveState, object> Keeping = new();

    public static void Set(ForcedMoveState move, bool keepFacing)
    {
        if (keepFacing) Keeping.AddOrUpdate(move, true);
        else Keeping.Remove(move);
    }

    public static bool Keeps(ForcedMoveState move) => Keeping.TryGetValue(move, out _);
}
