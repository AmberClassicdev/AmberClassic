using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Maps;

/// <summary>
/// The level props Riot's server creates in the spawn burst (SpawnLevelProp, 150 0xCD), after the turrets and before EndSpawn: the shopkeepers,
/// the Yonkeys of Summoner's Rift and the braziers, chains and gears of the Twisted Treeline. Every one is branch 1 (placed at the scene
/// spawner of its name), team 300, node 0x40; the facing's first float is the angle in degrees, the other two are 0.
/// Sources: Summoner's Rift, the 1.0.0.150 spectator replay 97b41d48 (the same four props in the two 1.0.0.150 player replays); the Twisted
/// Treeline, the three 1.0.0.151 spectator replays (0b45a6be, 6204835c, 8c52f4f3). The 1.0.0.151 notes do not touch the Twisted Treeline's
/// scenery, and each of the fourteen props whose <c>.sco</c> the 1.0.0.150 client ships sits at its CentralPoint plus the offset below, to the
/// hundredth. The Proving Grounds (map 3) has no 1.0.0.150 replay: the only one is a 1.0.0.151 ARAM whose two shopkeepers stand about 80
/// units from the 150 client's <c>.sco</c> with their names swapped, so map 3 sends none, as before. The Crystal Scar keeps
/// <c>DominionProps</c>.
/// </summary>
public static class MapLevelProps
{
    public const byte NodeId = 0x40;
    public const uint NeutralTeam = 300;

    /// <summary>One prop as Riot's server sent it: name, prop (the character), position, facing in degrees, offset.</summary>
    public sealed record Prop(string Name, string PropName, Position3 Position, double FacingDegrees, Position3 Offset)
    {
        public uint NetId => MapDefinitions.BuildingNetId(Name);
    }

    private static Prop P(string name, string prop, double x, double y, double z, double facing, double ox, double oy, double oz) =>
        new(name, prop, new Position3(x, y, z), facing, new Position3(ox, oy, oz));

    /// <summary>Summoner's Rift, in Riot's order.</summary>
    public static readonly IReadOnlyList<Prop> SummonersRift =
    [
        P("LevelProp_Yonkey", "Yonkey", 12710.18, 50.41, 14155.59, 66, 122.22, -33.33, -133.33),
        P("LevelProp_ShopMale1", "ShopMale", -99.56, 191.4, 855.66, 158, 0, 0, 0),
        P("LevelProp_ShopMale", "ShopMale", 13357.51, 194.97, 14267.9, 224, 33.33, 0, -44.44),
        P("LevelProp_Yonkey1", "Yonkey", -98.28, 109.89, 1724.72, 30, -11.11, 0, -22.22),
    ];

    /// <summary>The Twisted Treeline, in Riot's order.</summary>
    public static readonly IReadOnlyList<Prop> TwistedTreeline =
    [
        P("LevelProp_TT_Shopkeeper1", "TT_Shopkeeper", 14169.09, 178.19, 7916.99, 150, 22.22, 33.33, -66.67),
        P("LevelProp_TT_Shopkeeper", "TT_Shopkeeper", 1241.67, 184.22, 7916.24, 208, -66.67, 22.22, -55.56),
        P("LevelProp_TT_Chains_Bot_Lane", "TT_Chains_Bot_Lane", 3624.28, -100.44, 3730.97, 0, 88.89, -33.33, 66.67),
        P("LevelProp_TT_Nexus_Gears", "TT_Nexus_Gears", 3000.0, 19.51, 7289.68, 0, 0, 144.44, 0),
        P("LevelProp_TT_Brazier1", "TT_Brazier", 1372.04, 580.1, 5049.91, 134, 11.11, 288.89, -22.22),
        P("LevelProp_TT_Brazier2", "TT_Brazier", 390.24, 663.78, 6517.92, 0, -33.33, 277.78, -11.11),
        P("LevelProp_TT_Brazier3", "TT_Brazier", 399.42, 692.22, 8021.06, 0, -22.22, 300.0, 0),
        P("LevelProp_TT_Brazier4", "TT_Brazier", 1314.29, 582.84, 9495.58, 48, -33.33, 277.78, 22.22),
        P("LevelProp_TT_Speedshrine_Gears", "TT_Speedshrine_Gears", 7706.31, -124.93, 6720.39, 0, 0, 0, 0),
        P("LevelProp_TT_Brazier5", "TT_Brazier", 14091.11, 582.84, 9530.34, 120, 11.11, 277.78, 0),
        P("LevelProp_TT_Brazier6", "TT_Brazier", 14990.46, 675.81, 8053.91, 0, -22.22, 266.67, -11.11),
        P("LevelProp_TT_Brazier7", "TT_Brazier", 15016.35, 664.7, 6532.84, 0, -11.11, 255.56, -11.11),
        P("LevelProp_TT_Brazier8", "TT_Brazier", 14102.99, 580.5, 5098.37, 36, 0, 244.44, 11.11),
        P("LevelProp_TT_Chains_Order_Base", "TT_Chains_Order_Base", 3778.36, -496.07, 7573.52, 0, -233.33, -333.33, 277.78),
        P("LevelProp_TT_Chains_Xaos_Base", "TT_Chains_Xaos_Base", 11636.06, -551.63, 7618.67, 0, 200.0, -388.89, 333.33),
        P("LevelProp_TT_Chains_Order_Periph", "TT_Chains_Order_Periph", 759.18, 507.99, 4740.94, 0, -155.56, 44.44, 222.22),
        P("LevelProp_TT_Nexus_Gears1", "TT_Nexus_Gears", 12392.03, -2.71, 7244.36, 180, -44.44, 122.22, -122.22),
    ];

    /// <summary>The props of a map (1 Summoner's Rift, 10 the Twisted Treeline); none for the others.</summary>
    public static IReadOnlyList<Prop> For(int mapId) => mapId switch
    {
        1 => SummonersRift,
        10 => TwistedTreeline,
        _ => [],
    };

    /// <summary>The spawn burst's creates for a map.</summary>
    public static IReadOnlyList<PlaintextPacket> SpawnPackets(int mapId) =>
        For(mapId).Select(prop => LevelPropPackets.Create(prop.NetId, NodeId, prop.Position,
            new Position3(prop.FacingDegrees, 0.0, 0.0), prop.Offset, NeutralTeam, branch: 1, raw51: 0, prop.Name, prop.PropName)).ToArray();
}
