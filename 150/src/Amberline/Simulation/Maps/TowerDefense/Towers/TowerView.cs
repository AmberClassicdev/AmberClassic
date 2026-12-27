using System.Buffers.Binary;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>A player's camera, from the client's own reports (WorldSendCameraServer): where it is and, in ten-thousandths, where it looks.</summary>
public readonly record struct TowerView(int X, int Y, int Z, int DirX, int DirY, int DirZ)
{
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
}
