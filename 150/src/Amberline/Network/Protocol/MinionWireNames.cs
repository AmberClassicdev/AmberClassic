using System.Runtime.CompilerServices;
using Amberline.Core;

namespace Amberline.Network.Protocol;

/// <summary>
/// 1.0.0.150: the name a script gave the unit it spawned (BBSpawnMinion's Name), sent in the spawn packet's name field beside the character
/// (Skin) field. Riot's 1.0.0.150 and 1.0.0.151 traffic (150/replays, 1 860 minion spawns, 0x7A alone or inside EnterVisibility) sends the
/// script's Name there: Spiderling and VolatileSpiderling for EliseSpiderling, k for TestCubeRender, Seed for SyndraSphere, Blinky/Inky/Clyde
/// for Yorick's ghouls, HiddenMinion for OlafAxe, DoABarrelRoll for MaokaiSproutling, MonkeyKingClone, RighteousGustLauncher; a ward's name is its
/// character. The engine keeps the character in <see cref="Entity.Name"/>, so the script's name is held here (host/ is shared with 132).
/// </summary>
public static class MinionWireNames
{
    private static readonly ConditionalWeakTable<Entity, string> Names = new();

    public static void Set(Entity unit, string name)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (string.IsNullOrWhiteSpace(name) || string.Equals(name, unit.Name, StringComparison.Ordinal)) return;
        Names.AddOrUpdate(unit, name);
    }

    /// <summary>The name to send for <paramref name="unit"/>: the script's, else <paramref name="fallback"/>.</summary>
    public static string Of(Entity unit, string fallback) => Names.TryGetValue(unit, out var name) ? name : fallback;
}
