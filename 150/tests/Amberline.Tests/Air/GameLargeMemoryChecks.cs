using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using Amberline.AirCompanion;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL: <see cref="GameLargeMemory"/> starts the game from a 4 GB copy, and from Riot's own file whenever the copy is in doubt.</summary>
public static class GameLargeMemoryChecks
{
    [Check("air.p150-4gb-copy-made-and-repaired")]
    public static void TheCopyIsMadeOnceRepairedAndDiffersByOneByte() => In((folder, stock, bytes) =>
    {
        var (own, large) = Digests(bytes);
        var copy = Path.Combine(folder, GameLargeMemory.CopyName);
        TestAssert.True(GameLargeMemory.Choose(stock, own, large).Executable == copy, "the copy is made and chosen");
        var made = File.ReadAllBytes(copy);
        var changed = Enumerable.Range(0, bytes.Length).Where(index => made[index] != bytes[index]).ToArray();
        TestAssert.True(made.Length == bytes.Length && changed is [GameLargeMemory.FlagOffset] && made[changed[0]] == 0x22, "only the flag's byte differs");
        TestAssert.True(File.ReadAllBytes(stock).AsSpan().SequenceEqual(bytes), "Riot's file is untouched");

        var written = File.GetLastWriteTimeUtc(copy);
        TestAssert.True(GameLargeMemory.Choose(stock, own, large).Executable == copy && File.GetLastWriteTimeUtc(copy) == written, "a right copy is not written again");
        File.WriteAllBytes(copy, made[..100]);
        TestAssert.True(GameLargeMemory.Choose(stock, own, large).Executable == copy && File.ReadAllBytes(copy).AsSpan().SequenceEqual(made), "a damaged copy is made again");
        TestAssert.True(Directory.GetFiles(folder).Length == 2, "nothing else is left in the folder");
    });

    [Check("air.p150-4gb-copy-falls-back")]
    public static void AnythingInTheWayKeepsRiotsFile() => In((folder, stock, bytes) =>
    {
        var (own, large) = Digests(bytes);
        var copy = Path.Combine(folder, GameLargeMemory.CopyName);
        TestAssert.True(GameLargeMemory.Choose(stock).Executable == stock && !File.Exists(copy), "another executable gets no copy");
        TestAssert.True(GameLargeMemory.Choose(stock, own, own).Executable == stock && !File.Exists(copy), "a copy that is not the expected one is not written");
        Directory.CreateDirectory(copy);
        TestAssert.True(GameLargeMemory.Choose(stock, own, large).Executable == stock, "a copy that cannot be written keeps Riot's file");
        Directory.Delete(copy);
        GameLargeMemory.TurnOff(folder);
        TestAssert.True(GameLargeMemory.Choose(stock, own, large).Executable == stock && !File.Exists(copy), "a copy that was turned off is not used");
        File.Delete(Path.Combine(folder, GameLargeMemory.OffFile));
        TestAssert.True(GameLargeMemory.Choose(stock, own, large).Executable == copy, "deleting the file tries it again");
    });

    [Check("air.p150-4gb-copy-that-does-not-start")]
    public static void ACopyThatCannotStartIsFollowedByRiotsFile() => In((folder, stock, _) =>
    {
        var copy = Path.Combine(folder, GameLargeMemory.CopyName);
        foreach (var refuse in new Func<Process?>[] { () => null, () => throw new Win32Exception(225) })
        {
            var tried = new List<string>();
            var start = new ProcessStartInfo(stock) { WorkingDirectory = folder };
            start.ArgumentList.Add("8393");
            using var game = GameLargeMemory.Start(start, copy, _ => { }, info =>
            {
                tried.Add(info.FileName);
                TestAssert.True(info.WorkingDirectory == folder && info.ArgumentList is ["8393"], "folder and arguments are the same for both");
                return info.FileName == copy ? refuse() : Process.GetCurrentProcess();
            });
            TestAssert.True(game is not null && tried is [var first, var second] && first == copy && second == stock, "the copy, then Riot's file");
        }
    });

    [Check("air.p150-4gb-copy-that-ends-at-once")]
    public static void ACopyThatEndsAtOnceIsTurnedOff() => In((folder, stock, _) =>
    {
        var off = Path.Combine(folder, GameLargeMemory.OffFile);
        var start = new ProcessStartInfo(stock);
        using var game = GameLargeMemory.Start(start, Path.Combine(folder, GameLargeMemory.CopyName), _ => { }, _ =>
            Process.Start(new ProcessStartInfo("dotnet", "--version") { RedirectStandardOutput = true, UseShellExecute = false }));
        for (var wait = 0; wait < 90 && !File.Exists(off); wait++) Thread.Sleep(100);
        TestAssert.True(File.Exists(off), "the next start uses Riot's file");
    });

    [Check("server.host-file-share-without-the-4gb-copy")]
    public static void TheCopyIsNeverShared()
    {
        foreach (var name in new[] { GameLargeMemory.CopyName, GameLargeMemory.CopyName + ".part", GameLargeMemory.OffFile })
            TestAssert.True(HostFileShare.Private(name, release: true), name + " is not shared");
        TestAssert.True(!HostFileShare.Private("League of Legends.exe", release: true), "Riot's executable is shared");
    }

    private static (string Own, string Large) Digests(byte[] bytes)
    {
        var large = bytes.ToArray();
        large[GameLargeMemory.FlagOffset] = GameLargeMemory.Large;
        return (Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToHexString(SHA256.HashData(large)));
    }

    /// <summary>A folder of its own with a made-up "League of Legends.exe" that has Riot's value at the flag's place.</summary>
    private static void In(Action<string, string, byte[]> check)
    {
        var folder = Path.Combine(Path.GetTempPath(), "p150-4gb-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var bytes = new byte[4096];
            new Random(150).NextBytes(bytes);
            bytes[GameLargeMemory.FlagOffset] = GameLargeMemory.Stock;
            var stock = Path.Combine(folder, "League of Legends.exe");
            File.WriteAllBytes(stock, bytes);
            check(folder, stock, bytes);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
