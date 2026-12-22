namespace Amberline.Core;

/// <summary>
/// The 1.0.0.150 line's own maps: the new Twisted Treeline (patch notes V1.0.0.150: "Twisted Treeline has been remade"), LEVELS/Map10,
/// AIR 1.70's <c>GameMap.TWISTED_TREELINE_ID</c> (MapGeneratedData: "TwistedTreeline", six players). The winter rift of the 132 line
/// (LEVELS/Map6) is not in the 150 data (<see cref="Winter"/> is the owner's addition) and retail had retired it before patch 1.0.0.141 (wiki Proving Grounds: the ARAM map took the
/// UI hooks of "the upcoming removal of Winter Summoner's Rift").
/// </summary>
public static partial class GameMaps
{
    /// <summary>The new Twisted Treeline, LEVELS/Map10 (AIR 1.70 GameMap.TWISTED_TREELINE_ID = 10), CLASSIC.</summary>
    public const int TwistedTreeline2012 = 10;

    /// <summary>The maps this line loads beyond Summoner's Rift, the Proving Grounds and The Crystal Scar (<see cref="IsSupported"/>).</summary>
    public static IReadOnlyList<int> LineMaps { get; } = [TwistedTreeline2012];

    /// <summary>The ids <see cref="IsSupported"/> accepts, for the refusal messages of every <c>--map-id</c> gate.</summary>
    public const string SupportedText =
        "1 (Summoner's Rift), 2 (its autumn scenery), 3 (the Proving Grounds: the Basic Tutorial, or ARAM), 4 (the old Twisted Treeline), 6 (Summoner's Rift's winter scenery), 8 (The Crystal Scar) or " +
        "10 (the Twisted Treeline)";
}
