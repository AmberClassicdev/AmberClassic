using System.Security.Cryptography;
using System.Text;
using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL: the old Twisted Treeline's own music in the player's game (<see cref="OldTreelineMusic"/>).</summary>
public static class OldTreelineMusicChecks
{
    /// <summary>
    /// Needs the player's game files (GAME_DATA_ROOT, the release folder) and the part: from the folder AMBERLINE_SERVER_PARTS names, else from the
    /// file host.
    /// </summary>
    [Check("air.p150-old-treeline-music")]
    public static void GivesMap4ItsOwnMusic()
    {
        var release = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? throw new InvalidOperationException("GAME_DATA_ROOT is not set");
        var folder = Path.Combine(Path.GetTempPath(), "old-treeline-music-" + Guid.NewGuid().ToString("N"));
        var fetched = 0;
        static void NotAsked(string target) => throw new InvalidOperationException("the part was asked for");
        static void NoHost(string target) => throw new IOException("no host");
        void Given(string target) { fetched++; File.Copy(Path.Combine(Environment.GetEnvironmentVariable("AMBERLINE_SERVER_PARTS")!, "old-treeline-music-1.zip"), target, overwrite: true); }
        Action<string>? part = Environment.GetEnvironmentVariable("AMBERLINE_SERVER_PARTS") is { Length: > 0 } ? Given : null;
        static string Sha(string path) { using var file = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(file)); }
        string[] names = [Path.Combine("DATA", "Sounds", "FMOD", "GameMusicEvents_bank00.fsb"), Path.Combine("DATA", "Sounds", "FMOD", "LoL_Audio.fev"), Path.Combine("LEVELS", "Map4", "Constants.var")];
        var stock = new[] { OldTreelineMusic.StockBank, OldTreelineMusic.StockProject, OldTreelineMusic.StockConstants };
        var changed = new[] { OldTreelineMusic.NewBank, OldTreelineMusic.NewProject, OldTreelineMusic.NewConstants };
        string At(int index) => Path.Combine(folder, names[index]);
        void Put(int index) { Directory.CreateDirectory(Path.GetDirectoryName(At(index))!); File.Copy(Path.Combine(release, names[index]), At(index), overwrite: true); }
        void Hold(OldTreelineMusic.Pin[] pins, string when)
        {
            for (var index = 0; index < names.Length; index++) TestAssert.Equal(pins[index].Sha256, Sha(At(index)), names[index] + ", " + when);
            TestAssert.False(Directory.GetFiles(folder, "*.music", SearchOption.AllDirectories).Length > 0, "no temporary file stays, " + when);
        }
        try
        {
            Directory.CreateDirectory(folder);
            TestAssert.Equal("no music files or no Map4", OldTreelineMusic.Apply(folder, NotAsked));
            for (var index = 0; index < names.Length; index++) Put(index);
            Hold(stock, "the release's files");

            var refused = false;
            try { OldTreelineMusic.Apply(folder, NoHost); } catch (IOException) { refused = true; }
            TestAssert.True(refused, "no change without the part");
            Hold(stock, "after a start without the host");

            TestAssert.Equal("changed", OldTreelineMusic.Apply(folder, part));
            Hold(changed, "changed");
            TestAssert.Equal(0, Directory.GetFiles(folder).Length, "the part is not kept");
            TestAssert.Equal("ready", OldTreelineMusic.Apply(folder, NotAsked), "a second start changes nothing");

            // Only the cue's two digits differ in Map4's file.
            var (before, after) = (File.ReadAllBytes(Path.Combine(release, names[2])), File.ReadAllBytes(At(2)));
            TestAssert.Equal(2, before.Zip(after).Count(pair => pair.First != pair.Second), "bytes changed in Map4's Constants.var");
            TestAssert.True(Encoding.Latin1.GetString(after).Split('\n').Any(line => line.StartsWith("aud_FMODMusicCueID", StringComparison.Ordinal) && line.Contains(" 45 ")), "Map4 asks for the old music");

            // A game whose music files went back to stock must not keep asking for the added cue: that closes the game.
            foreach (var index in new[] { 0, 1 })
            {
                Put(index);
                refused = false;
                try { OldTreelineMusic.Apply(folder, NoHost); } catch (IOException) { refused = true; }
                TestAssert.True(refused, "the part is needed again");
                TestAssert.Equal(stock[2].Sha256, Sha(At(2)), "Map4 asks for the stock cue until the music is back");
                TestAssert.Equal("changed", OldTreelineMusic.Apply(folder, part));
                Hold(changed, "changed again");
            }

            // Somebody's own project file: nothing but Map4's cue is given back.
            File.WriteAllBytes(At(1), [1, 2, 3]);
            TestAssert.Equal("left as it is (not the stock files)", OldTreelineMusic.Apply(folder, NotAsked));
            TestAssert.Equal(3L, new FileInfo(At(1)).Length, "the player's file is untouched");
            TestAssert.Equal(stock[2].Sha256, Sha(At(2)), "Map4 asks for the stock cue");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
