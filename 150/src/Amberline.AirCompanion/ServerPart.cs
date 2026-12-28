using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL: the small pieces built from the client's own files that a change of the game needs. They are not in this repository: they come from the
/// project's file host, pinned by SHA-256, only when a file is still to be changed. Without them the game plays as it is.
/// </summary>
internal static class ServerPart
{
    internal static readonly Uri Host = new("https://files.amberclassic.dev/150-v2/parts/");
    private const int Limit = 1 << 20;

    /// <summary>The piece called <paramref name="name"/>. An <see cref="IOException"/> when the host does not give it, so the caller leaves the game as it is.</summary>
    internal static byte[] Fetch(string name, string sha256)
    {
        try
        {
            using var client = new HttpClient(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(5) })
            { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = Limit };
            // On a pool thread: a start made from a window's thread must not wait for itself.
            return Checked(name, Task.Run(() => client.GetByteArrayAsync(new Uri(Host, name))).GetAwaiter().GetResult(), sha256);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        { throw new IOException($"{name} could not be downloaded ({exception.Message})", exception); }
    }

    internal static byte[] Checked(string name, byte[] bytes, string sha256) =>
        Convert.ToHexString(SHA256.HashData(bytes)) == sha256 ? bytes : throw new InvalidDataException($"{name} is not the expected file");
}
