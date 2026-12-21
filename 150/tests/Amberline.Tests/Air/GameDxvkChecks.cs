using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL: <see cref="GameDxvk.Remove"/> takes off the DXVK an earlier build put and never a player's own d3d9.dll.</summary>
public static class GameDxvkChecks
{
    [Check("air.p150-dxvk-removed-only-when-ours")]
    public static void DxvkRemovedOnlyWhenOurs()
    {
        var game = Path.Combine(Path.GetTempPath(), "dxvk-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(game);
        try
        {
            TestAssert.True(GameDxvk.Remove(game).StartsWith("not used", StringComparison.Ordinal), "nothing to remove");
            var dll = Path.Combine(game, GameDxvk.DllName);
            var state = Path.Combine(game, GameDxvk.StateFile);
            File.WriteAllText(dll, "the player's own wrapper");
            File.WriteAllText(state, "on 2026-12-21");
            GameDxvk.Remove(game);
            TestAssert.True(File.Exists(dll), "a d3d9.dll that is not DXVK's stays");
            TestAssert.True(!File.Exists(state), "the state file is deleted");
            TestAssert.True(!GameDxvk.IsOurs(dll), "a foreign file is not ours");
        }
        finally { Directory.Delete(game, recursive: true); }
    }
}
