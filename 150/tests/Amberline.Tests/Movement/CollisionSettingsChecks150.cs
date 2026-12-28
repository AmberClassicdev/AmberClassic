using Amberline.Data;
using Amberline.Simulation.Movement;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: exehost runs the client's movement code with the [Collision] settings the client loads from <c>DATA/CFG/defaults/NSEAI.cfg</c>, not
/// with the executable's fallbacks. The expected words are the ones read in the running client's memory (28 December 2026).
/// </summary>
public static class CollisionSettingsChecks150
{
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

    [Check("movement.p150-collision-settings-are-the-clients")]
    public static void SettingsAreTheClients()
    {
        var settings = ExeHostProcess.CollisionSettings(GameDataPaths.Default.Data("CFG/defaults/NSEAI.cfg"));
        TestAssert.Equal(new[]
        {
            Bits(0.25f), Bits(50f), Bits(0.2f), 1u, 0u, Bits(1.5f), Bits(5000f), Bits(2000f), Bits(0.25f), Bits(70f), Bits(30f), Bits(5f),
        }, settings.ToArray(), "the shipped file's values");

        var folder = Path.Combine(Path.GetTempPath(), "league-p150-nseai-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var file = Path.Combine(folder, "NSEAI.cfg");
            TestAssert.Equal(0, ExeHostProcess.CollisionSettings(file).Count, "no file: the executable keeps its fallbacks");
            File.WriteAllText(file, "[Collision]\n");
            TestAssert.Equal(new[]
            {
                Bits(0.2f), Bits(0.1f), Bits(0.05f), 1u, 0u, Bits(1.5f), Bits(500f), Bits(2000f), Bits(0.25f), Bits(100f), Bits(100f), Bits(50f),
            }, ExeHostProcess.CollisionSettings(file).ToArray(), "an empty section: the loader's fallbacks");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Check("movement.p150-exehost-takes-the-collision-settings", Serial = true, TimeoutSeconds = 120)]
    public static void HelperTakesTheSettings()
    {
        var paths = GameDataPaths.Default;
        var grid = NavigationGrid.Load(paths);
        var gridPath = Amberline.Core.MapDefinitions.NavigationGridPath(paths);
        var exe = Path.Combine(paths.Root, "League of Legends.exe");
        var helper = ExeHostProcess.Locate();
        TestAssert.Equal(null, ExeHostProcess.Unavailable(helper, exe, gridPath), "the helper can run (AMBERLINE_EXEHOST, the stock EXE)");
        using (var process = new ExeHostProcess(helper!, exe, gridPath, grid, ExeHostProcess.CollisionSettings(paths.Data("CFG/defaults/NSEAI.cfg"))))
            TestAssert.Equal(12, process.CollisionSettingsTaken, "the helper stored every setting");
        using (var process = new ExeHostProcess(helper!, exe, gridPath, grid, []))
            TestAssert.Equal(0, process.CollisionSettingsTaken, "none given, none stored");
        TestAssert.Throws<ExeHostException>(() => new ExeHostProcess(helper!, exe, gridPath, grid, [1u]).Dispose());
    }
}
