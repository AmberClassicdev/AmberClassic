using System.IO.Compression;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner's choice of 1 January 2027): the old Twisted Treeline (LEVELS\Map4) plays its own music again; 1.0.0.150 gave its music cue to the
/// new map. Three files change: the music bank gets the three old tracks at its end, <c>LoL_Audio.fev</c> one more cue for them, and Map4's
/// <c>Constants.var</c> asks for that cue. The other cues and maps stay as they are. What is added comes from the file host (<c>tools/old-treeline-music</c>
/// says how it is made), once. Only the exact stock files are changed.
/// <para>Map4's file is written last and given back first: a cue the other two files do not have would close the game.</para>
/// </summary>
internal static class OldTreelineMusic
{
    /// <summary>A file of the game: its size and SHA-256.</summary>
    internal sealed record Pin(long Size, string Sha256);

    internal static readonly Pin StockBank = new(63_397_376, "F624B91D26336E8596EF54F73DA74CFD48DEDFAB1C2EAC4D1F110F0BC5EA4F72");
    internal static readonly Pin StockProject = new(2_233_591, "47E6969D896B58D83D0FD16F2334FED1D0DEBF013B7D275A685F12FDF6DE43A2");
    internal static readonly Pin StockConstants = new(10_816, "36F22BECCCCD1C4FC962693AD96F7250259C2674E2F52D7AF86BE86DED10B597");
    internal static readonly Pin NewBank = new(69_745_152, "532227B6DC3A19ADB91C1EBB25934742348FF248270FBB6F44A714A9F4E55A8A");
    internal static readonly Pin NewBankHead = new(4_640, "41461BCF84579B727AF4B107D19886642C54FDA5C47A7FD34A91562E280D2CED");
    internal static readonly Pin NewProject = new(2_234_963, "C312F79CF3563437FDFEE9ACB7E342E239A4787745642015D9503A15D043DF23");
    internal static readonly Pin NewConstants = new(10_816, "3CA3819450DE14F0D545B6BDD06C4C497D06F104E8A46F794E969C06E832C437");

    /// <summary>The headers of the stock bank, which the new ones replace; the sound data follows.</summary>
    private const int StockHead = 48 + 4336;

    internal static readonly ClientBundleDownload.Source Part = new(new Uri(ServerPart.Host, "old-treeline-music-1.zip"), 6_380_919,
        "85C97238681B61C3FC5D5406FF6E78D302D0D7BA0F1AF98BFBF16CE64F3A4A5D", 80_000_000, "the old Twisted Treeline's music");

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gives <paramref name="gameRelease"/> the old music; returns what it did, for the start's log. <paramref name="fetch"/> puts the part at the path it
    /// is given (<see cref="Download"/>; a test's own otherwise).
    /// </summary>
    internal static string Apply(string gameRelease, Action<string>? fetch = null)
    {
        var sounds = Path.Combine(gameRelease, "DATA", "Sounds", "FMOD");
        var (bank, project, constants) = (Path.Combine(sounds, "GameMusicEvents_bank00.fsb"), Path.Combine(sounds, "LoL_Audio.fev"),
            Path.Combine(gameRelease, "LEVELS", "Map4", "Constants.var"));
        if (!File.Exists(bank) || !File.Exists(project) || !File.Exists(constants)) return "no music files or no Map4";
        bool newBank = IsNewBank(bank), newProject = Is(project, NewProject), asks = Is(constants, NewConstants);
        if (newBank && newProject && asks) return "ready";
        if (asks)
        {
            Write(constants, SetCue(File.ReadAllBytes(constants), 45, 12));
            if (!Is(constants, StockConstants)) throw new InvalidDataException("Map4's Constants.var did not get its stock text back");
        }
        if (!(newBank || Is(bank, StockBank)) || !(newProject || Is(project, StockProject)) || !Is(constants, StockConstants))
            return "left as it is (not the stock files)";
        if (!newBank || !newProject)
        {
            var zip = Path.Combine(gameRelease, ".amber-" + Path.GetFileName(Part.Address.AbsolutePath));
            (fetch ?? Download)(zip);
            using (var part = ZipFile.OpenRead(zip))
            {
                if (!newBank)
                {
                    var temporary = bank + ".music";
                    using (var stock = File.OpenRead(bank))
                    using (var next = File.Create(temporary))
                    {
                        next.Write(Entry(part, "bank-head.bin"));
                        stock.Position = StockHead;
                        stock.CopyTo(next);
                        next.Write(Entry(part, "bank-tail.bin"));
                    }
                    Place(temporary, bank, NewBank);
                }
                if (!newProject)
                {
                    File.Copy(project, project + ".before-music", overwrite: true);
                    File.WriteAllBytes(project + ".music", Entry(part, "LoL_Audio.fev"));
                    Place(project + ".music", project, NewProject);
                }
            }
            File.Delete(zip);
        }
        File.WriteAllBytes(constants + ".music", SetCue(File.ReadAllBytes(constants), 12, 45));
        Place(constants + ".music", constants, NewConstants);
        return "changed";
    }

    /// <summary>The part, from the file host; a slow download goes on at the next start.</summary>
    private static void Download(string target)
    {
        using var stop = new CancellationTokenSource(Patience);
        try
        {
            using var client = ClientBundleDownload.Client();
            // On a pool thread: a start made from a window's thread must not wait for itself.
            Task.Run(() => ClientBundleDownload.DownloadAsync(client, Part, target, null, stop.Token)).GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        { throw new IOException($"the music could not be downloaded ({exception.Message})", exception); }
    }

    /// <summary>The bank is large and read at every start, so a changed one is known by its size and its headers.</summary>
    internal static bool IsNewBank(string path)
    {
        if (new FileInfo(path).Length != NewBank.Size) return false;
        using var file = File.OpenRead(path);
        var head = new byte[NewBankHead.Size];
        file.ReadExactly(head);
        return Convert.ToHexString(SHA256.HashData(head)) == NewBankHead.Sha256;
    }

    private static bool Is(string path, Pin pin)
    {
        if (new FileInfo(path).Length != pin.Size) return false;
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file)) == pin.Sha256;
    }

    private static void Place(string temporary, string path, Pin pin)
    {
        if (!Is(temporary, pin))
        {
            File.Delete(temporary);
            throw new InvalidDataException(Path.GetFileName(path) + ": the change did not give the expected file");
        }
        File.Move(temporary, path, overwrite: true);
    }

    private static void Write(string path, byte[] bytes)
    {
        File.WriteAllBytes(path + ".music", bytes);
        File.Move(path + ".music", path, overwrite: true);
    }

    private static byte[] Entry(ZipArchive part, string name)
    {
        using var stream = (part.GetEntry(name) ?? throw new InvalidDataException("the music part has no " + name)).Open();
        var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }

    /// <summary>Map4's music cue, both two digits: the rest of the file stays as it is.</summary>
    private static byte[] SetCue(byte[] constants, int from, int to)
    {
        var line = constants.AsSpan().IndexOf("aud_FMODMusicCueID"u8);
        var at = line < 0 ? -1 : line + constants.AsSpan(line).IndexOf((byte)'=') + 1;
        while (at > 0 && at < constants.Length && constants[at] is (byte)' ' or (byte)'\t') at++;
        var next = (byte[])constants.Clone();
        if (at <= 0 || !next.AsSpan(at).StartsWith(System.Text.Encoding.ASCII.GetBytes(from.ToString()))) throw new InvalidDataException("Map4's Constants.var has no music cue " + from);
        System.Text.Encoding.ASCII.GetBytes(to.ToString()).CopyTo(next, at);
        return next;
    }
}
