using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// A player's camera, from the client's own reports (WorldSendCameraServer): what lies under a point of the screen. The world's X goes to the
/// right of the screen and its Z up; the client looks at it from the south, always the same way, and zooms by moving the camera.
/// </summary>
public readonly record struct TowerView(double X, double Y, double Z, double DirX, double DirY, double DirZ)
{
    /// <summary>Half the camera's vertical angle, as a tangent (48.7 degrees from top to bottom, measured on the real client).</summary>
    private static readonly double HalfHeight = Math.Tan(24.35 * Math.PI / 180.0);

    /// <summary>Null for any other packet and for a camera that does not look down.</summary>
    public static TowerView? Read(ReadOnlySpan<byte> packet)
    {
        if (packet.Length != 34 || packet[0] != TutorialPackets.CameraClientOpcode) return null;
        Span<double> values = stackalloc double[6];
        for (var index = 0; index < 6; index++)
        {
            values[index] = BinaryPrimitives.ReadSingleLittleEndian(packet[(5 + 4 * index)..]);
            if (!double.IsFinite(values[index])) return null;
        }
        var length = Math.Sqrt(values[3] * values[3] + values[4] * values[4] + values[5] * values[5]);
        return length < 1e-3 || values[4] / length > -0.1 || values[4] / length < -0.999 ? null
            : new TowerView(values[0], values[1], values[2], values[3] / length, values[4] / length, values[5] / length);
    }

    /// <summary>
    /// How far the line of sight through a point of the screen passes from an upright body: <paramref name="foot"/> on the ground at
    /// <paramref name="ground"/>, <paramref name="height"/> tall.
    /// </summary>
    /// <param name="across">0 at the left of the screen, 1 at the right.</param>
    /// <param name="down">0 at the top of the screen, 1 at the bottom.</param>
    /// <param name="aspect">The screen's width over its height.</param>
    public double Miss(double across, double down, double aspect, Position2 foot, double ground, double height)
    {
        // The screen's right is level, its up is square to both.
        var level = Math.Sqrt(DirX * DirX + DirZ * DirZ);
        var (rightX, rightZ) = (DirZ / level, -DirX / level);
        var (upX, upY, upZ) = (-DirY * DirX / level, level, -DirY * DirZ / level);
        var (right, up) = ((2.0 * across - 1.0) * HalfHeight * aspect, (1.0 - 2.0 * down) * HalfHeight);
        var (x, y, z) = (DirX + right * rightX + up * upX, DirY + up * upY, DirZ + right * rightZ + up * upZ);
        var length = Math.Sqrt(x * x + y * y + z * z);
        (x, y, z) = (x / length, y / length, z / length);

        var (footX, footY, footZ) = (foot.X - X, ground - Y, foot.Z - Z);
        var along = footX * x + footY * y + footZ * z;
        // The point of the body nearest to the line; the line is never upright, the camera does not look straight down.
        var rise = 1.0 - y * y < 1e-9 ? 0.0 : Math.Clamp((along * y - footY) / (1.0 - y * y), 0.0, height);
        footY += rise;
        along += rise * y;
        if (along <= 0.0) return double.PositiveInfinity;
        return Math.Sqrt(Math.Max(0.0, footX * footX + footY * footY + footZ * footZ - along * along));
    }
}
