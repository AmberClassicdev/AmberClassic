using System.Text;
using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class DxvkRemovalChecks
{
    private static byte[] Library(string product) =>
        [.. "MZ"u8, .. new byte[64], .. Encoding.Unicode.GetBytes("CompanyName\0\0Someone\0ProductName\0\0" + product + "\0ProductVersion\0\0" + "1.0\0"), .. new byte[8]];

    /// <summary>
    /// The player tool deletes DXVK from the game's folder (DxvkRemoval): its DLLs by their version resource, dxvk.conf, its cache and its logs. A
    /// Direct3D DLL of another product stays, even one that mentions DXVK elsewhere, as do the game's own files and anything in another folder.
    /// </summary>
    [Check("air.dxvk-removal")]
    public static void DxvkLeavesTheGameFolderAndNothingElseDoes()
    {
        var folder = Path.Combine(Path.GetTempPath(), "dxvk-removal-" + Guid.NewGuid().ToString("N"));
        var inner = Directory.CreateDirectory(Path.Combine(folder, "DATA")).FullName;
        string At(string name) => Path.Combine(folder, name);
        try
        {
            TestAssert.Equal("none", DxvkRemoval.Apply(folder), "a stock folder");

            string[] stay = ["League of Legends.exe", "cgD3D9.dll", "League of Legends.log", "League of Legends_d3d11.log"];
            foreach (var name in stay) File.WriteAllText(At(name), "the game's own");
            File.WriteAllBytes(Path.Combine(inner, "d3d9.dll"), Library("DXVK"));

            File.WriteAllBytes(At("d3d9.dll"), Library("DXVK"));
            File.WriteAllBytes(At("DXGI.dll"), Library("DXVK"));
            File.WriteAllText(At("dxvk.conf"), "d3d9.maxFrameRate = 60");
            File.WriteAllText(At("League of Legends.dxvk-cache"), "DXVK");
            File.WriteAllText(At("League of Legends_d3d9.log"), "info:  Game: League of Legends.exe\ninfo:  DXVK: v2.7.1\n");
            TestAssert.True(DxvkRemoval.Apply(folder).StartsWith("deleted ", StringComparison.Ordinal));
            foreach (var name in new[] { "d3d9.dll", "DXGI.dll", "dxvk.conf", "League of Legends.dxvk-cache", "League of Legends_d3d9.log" })
                TestAssert.False(File.Exists(At(name)), name + " is deleted");
            foreach (var name in stay) TestAssert.True(File.Exists(At(name)), name + " stays");
            TestAssert.True(File.Exists(Path.Combine(inner, "d3d9.dll")), "only the game's own folder is read");
            TestAssert.Equal("none", DxvkRemoval.Apply(folder), "a second run changes nothing");

            byte[] other = [.. Library("ReShade"), .. Encoding.Unicode.GetBytes("DXVK\0"), .. "dxvk.conf"u8];
            File.WriteAllBytes(At("d3d9.dll"), other);
            TestAssert.Equal("none; left: d3d9.dll is not DXVK's", DxvkRemoval.Apply(folder));
            TestAssert.Equal(Convert.ToHexString(other), Convert.ToHexString(File.ReadAllBytes(At("d3d9.dll"))), "another d3d9.dll is not touched");

            TestAssert.Equal("game folder not read (DirectoryNotFoundException)", DxvkRemoval.Apply(At("missing")), "it never stops a start");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    /// <summary>The same on real DXVK DLLs, when DXVK_SAMPLES names a folder that holds some (they are not in the repository).</summary>
    [Check("air.dxvk-removal-knows-the-releases")]
    public static void EveryReleaseIsKnown()
    {
        if (Environment.GetEnvironmentVariable("DXVK_SAMPLES") is not { Length: > 0 } samples) return;
        var read = 0;
        foreach (var path in Directory.GetFiles(samples, "*.dll", SearchOption.AllDirectories))
        {
            TestAssert.True(DxvkRemoval.IsDxvk(path), path);
            read++;
        }
        TestAssert.True(read > 0, "the samples were read");
    }
}
