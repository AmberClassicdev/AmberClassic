using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL. DXVK was put beside the game by builds 0.1.22 to 0.1.25 (owner's ask of 20 December 2026) and is no longer used (owner, 21 December
/// 2026: "Retire DXVK"). This class only takes it off again: at each start it deletes the <c>d3d9.dll</c> beside <c>League of Legends.exe</c> when that
/// file is exactly the DXVK 2.7.1 x32 file an earlier build put (size and SHA-256), and the <c>amberline-dxvk.txt</c> state file. A <c>d3d9.dll</c>
/// of anything else (the player's own) is never touched. Never stops a start.
/// </summary>
internal static class GameDxvk
{
    /// <summary>Size and SHA-256 of the DXVK 2.7.1 <c>x32\d3d9.dll</c> that earlier builds put.</summary>
    internal const long OurSize = 4_493_326;
    internal const string OurSha256 = "00ECD422B3B12E9D3B309785F3F19431405389D80EB4A37018EBC63E2D87D900";

    internal const string DllName = "d3d9.dll";

    /// <summary>The state file earlier builds wrote beside the exe.</summary>
    internal const string StateFile = "amberline-dxvk.txt";

    /// <summary>Takes DXVK off the game folder. Returns the words for the start's log.</summary>
    internal static string Remove(string game)
    {
        var dll = Path.Combine(game, DllName);
        var state = Path.Combine(game, StateFile);
        var words = new List<string>();
        if (File.Exists(dll))
        {
            if (IsOurs(dll)) { File.Delete(dll); words.Add("DXVK's d3d9.dll deleted"); }
            else words.Add("a d3d9.dll that is not DXVK's stays");
        }
        if (File.Exists(state)) { File.Delete(state); words.Add("state file deleted"); }
        return words.Count == 0 ? "not used" : "not used (" + string.Join(", ", words) + ")";
    }

    internal static bool IsOurs(string path)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != OurSize) return false;
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)) == OurSha256;
    }
}
