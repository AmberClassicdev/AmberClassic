using System.Security.Cryptography;
using System.Text;

namespace Amberline.Network.Sessions;

/// <summary>
/// NOT RETAIL (Amber addition): the encryption key of one seat, derived from the match key. A client receives only its own seat's key, so
/// it cannot build the key check of another seat or read another connection's packets. The host and the game server derive the same key;
/// a line turns it on in both (GameManager.SeatKeys sets <see cref="Variable"/> for the server it starts).
/// </summary>
public static class SeatKey
{
    /// <summary>Set to 1 beside <c>AMBERLINE_MATCH_KEY</c> when the seats have their own keys.</summary>
    public const string Variable = "AMBERLINE_SEAT_KEYS";

    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    /// <summary>16 ASCII letters and digits from HMAC-SHA256, the form of the match key.</summary>
    public static string Derive(string matchKey, ulong playerId)
    {
        ArgumentException.ThrowIfNullOrEmpty(matchKey);
        var hash = HMACSHA256.HashData(Encoding.ASCII.GetBytes(matchKey), Encoding.ASCII.GetBytes($"amberline-seat-{playerId}"));
        return string.Create(16, hash, static (key, bytes) =>
        {
            for (var index = 0; index < key.Length; index++) key[index] = Alphabet[(bytes[index * 2] << 8 | bytes[index * 2 + 1]) % Alphabet.Length];
        });
    }
}
