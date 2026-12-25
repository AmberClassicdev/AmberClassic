namespace Amberline.Tests.Air;

/// <summary>
/// Test oracle for a stock AIR 1.70 folder (patch 1.0.0.150, AIR 1.70.12_10_25_23_35, lol_air_client 0.0.0.220), with the sizes of the
/// reference copy in C:\amber-lab\clients\1.0.0.150\air. 1.70 is modular: a 6 KB LolClient.swf loader, lib\*.dat and mod\&lt;module&gt;\*.dat
/// (1.52 had a 7 MB LolClient.swf with mod_*.dat beside it, and an assets\championDetail folder 1.70 does not have).
/// The friend launcher and the companion (CompanionLine.AirFiles) must agree with it.
/// Files are sized with SetLength, so the fixture costs no real disk writes.
/// </summary>
public static class AirStockLayoutFixture
{
    public static readonly (string Name, long Size)[] Files =
    [
        ("LolClient.exe", 144384),
        ("LolClient.swf", 6284),
        ("META-INF\\AIR\\application.xml", 5270),
        ("mimetype", 59),
        ("Adobe AIR\\Versions\\1.0\\Adobe AIR.dll", 14072192),
        ("css\\fonts.swf", 180279),
        ("lib\\dependencies.properties", 4454),
        ("lib\\ClientLibDomain.dat", 139563),
        ("lib\\ClientLibSystem.dat", 54213),
        ("mod\\lgn\\mod_lgn.dat", 3957144),
        ("mod\\man\\mod_man.dat", 12052887),
        ("mod\\ser\\mod_ser.dat", 111364),
        ("mod\\cs\\mod_cs.dat", 753650),
        ("mod\\cg\\mod_csg.dat", 22591),
    ];

    public static readonly string[] Folders =
    [
        "assets\\data",
        "assets\\help",
        "assets\\htmlTemplates",
        "assets\\images",
        "assets\\locale",
        "assets\\rankedTeams",
        "assets\\sounds",
        "assets\\storeImages",
        "assets\\swfs",
        "lib",
        "mod",
    ];

    /// <summary>
    /// Writes the stock layout under <paramref name="root"/>. <paramref name="missing"/> drops one file or folder,
    /// <paramref name="truncated"/> shortens one file by a byte, and <paramref name="emptied"/> keeps a folder with no file.
    /// </summary>
    public static void Write(string root, string? missing = null, string? truncated = null, string? emptied = null)
    {
        foreach (var (name, size) in Files)
        {
            if (name == missing) continue;
            var file = Path.Combine(root, name.Replace('\\', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var stream = File.Create(file);
            stream.SetLength(name == truncated ? size - 1 : size);
        }
        foreach (var folder in Folders)
        {
            if (folder == missing) continue;
            var directory = Path.Combine(root, folder.Replace('\\', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(directory);
            if (folder != emptied) File.WriteAllBytes(Path.Combine(directory, "stock.bin"), [0]);
        }
    }
}
