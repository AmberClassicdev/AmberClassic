using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>A player's camera, from the client's own reports (WorldSendCameraServer): where it is and, in ten-thousandths, where it looks.</summary>
public readonly record struct TowerView(int X, int Y, int Z, int DirX, int DirY, int DirZ)
{
    /// <summary>Half of what the camera sees from top to bottom, as a tangent: 48.7 degrees in all, measured on the client. The movie has it too.</summary>
    private static readonly double HalfHeight = Math.Tan(24.35 * Math.PI / 180.0);

    /// <summary>Null for any other packet and for a camera that does not look down.</summary>
    public static TowerView? Read(ReadOnlySpan<byte> packet)
    {
        if (packet.Length != 34 || packet[0] != TutorialPackets.CameraClientOpcode) return null;
        Span<double> values = stackalloc double[6];
        for (var index = 0; index < 6; index++)
        {
            values[index] = BinaryPrimitives.ReadSingleLittleEndian(packet[(5 + 4 * index)..]);
            if (!(Math.Abs(values[index]) < 1e6)) return null;
        }
        var length = Math.Sqrt(values[3] * values[3] + values[4] * values[4] + values[5] * values[5]);
        if (length < 1e-3 || values[4] / length is > -0.1 or < -0.999) return null;
        return new TowerView(Round(values[0]), Round(values[1]), Round(values[2]),
            Round(values[3] / length * 10000.0), Round(values[4] / length * 10000.0), Round(values[5] / length * 10000.0));
    }

    private static int Round(double value) => (int)Math.Round(value);

    private (double X, double Y, double Z) Direction => (DirX / 10000.0, DirY / 10000.0, DirZ / 10000.0);

    /// <summary>The screen's right, which is level, and its up, square to both.</summary>
    private (double RightX, double RightZ, double UpX, double UpY, double UpZ) Axes()
    {
        var (dirX, dirY, dirZ) = Direction;
        var level = Math.Sqrt(dirX * dirX + dirZ * dirZ);
        return (dirZ / level, -dirX / level, -dirY * dirX / level, level, -dirY * dirZ / level);
    }

    /// <summary>The direction of the line of sight through a point of the screen.</summary>
    private (double X, double Y, double Z) Sight(double across, double down, double aspect)
    {
        var (dirX, dirY, dirZ) = Direction;
        var (rightX, rightZ, upX, upY, upZ) = Axes();
        var (right, up) = ((2.0 * across - 1.0) * HalfHeight * aspect, (1.0 - 2.0 * down) * HalfHeight);
        var (x, y, z) = (dirX + right * rightX + up * upX, dirY + up * upY, dirZ + right * rightZ + up * upZ);
        var length = Math.Sqrt(x * x + y * y + z * z);
        return (x / length, y / length, z / length);
    }

    /// <summary>The ground under a point of the screen, null when it shows none. <paramref name="height"/> is the ground's under a point.</summary>
    public Position2? Ground(double across, double down, double aspect, Func<Position2, double> height)
    {
        var (x, y, z) = Sight(across, down, aspect);
        if (y > -0.05) return null;
        var at = new Position2(X, Z);
        var ground = 0.0;
        // The ground is almost flat: a few steps from one height to the next settle on it.
        for (var turn = 0; turn < 5; turn++)
        {
            var along = (ground - Y) / y;
            if (along <= 0.0) return null;
            at = new Position2(X + along * x, Z + along * z);
            ground = height(at);
        }
        return at;
    }

    /// <summary>Where a point shows, from the middle of the screen, in heights of the screen.</summary>
    public (double Right, double Up) Project(Position2 at, double ground)
    {
        var (dirX, dirY, dirZ) = Direction;
        var (rightX, rightZ, upX, upY, upZ) = Axes();
        var (x, y, z) = (at.X - X, ground - Y, at.Z - Z);
        var depth = Math.Max(1.0, x * dirX + y * dirY + z * dirZ) * 2.0 * HalfHeight;
        return ((x * rightX + z * rightZ) / depth, (x * upX + y * upY + z * upZ) / depth);
    }
}
