namespace Amberline.Platform;

/// <summary>
/// The store home's content of this line. The copy that compiles is the seam, like <see cref="AirLine"/>: the shared store code reads these
/// values and holds none of its own. 1.0.0.150 line: the store of late October 2012. Sources: the wiki's V1.0.0.150 page (release 25 October
/// 2012, new champion Elise) and Surrender at 20, "Elise, the Spider Queen, Released!" (26 October 2012: "now available for purchase", 6300 IP
/// or 975 RP, her Deathblossom skin 975 RP, both in a bundle at a temporarily reduced 1462 RP). What the sources do not state is marked
/// Reconstruction.
/// </summary>
internal static class StoreLine
{
    // The NEW promo: Elise (champion 60), on sale from 26 October 2012. The subtitle is her client title (fontconfig 150
    // game_character_description_Elise). The body is Reconstruction wording from her two forms (fontconfig game_buff_tooltip_ElisePassive).
    public const string PromoItemId = "champion:60";
    public const string PromoSubtitle = "The Spider Queen";
    public const string PromoBody = "Elise strikes in Human Form, then shifts into a spider to hunt with her Spiderlings. New in this patch.";
    public static readonly IReadOnlyList<string> PromoArtKeys = ["champion-loading-60", "skin-loading-60001"];

    // The New Skins promo: her launch skin, Death Blossom Elise (fontconfig game_character_skin_displayname_Elise_1; "Deathblossom" in the
    // release post). Reconstruction wording.
    public const string SkinsTitle = "New Skins";
    public const string SkinsSubtitle = "Now in the store";
    public const string SkinsBody = "Death Blossom Elise is here!";
    public static readonly IReadOnlyList<string> SkinsArtKeys = ["skin-loading-60001"];

    /// <summary>
    /// What's New, newest first; the first one is the Featured Item: Elise and Death Blossom Elise, released together on 26 October 2012.
    /// Not done: the other items of that week's store (the Harrowing ward skins of the V1.0.0.150 notes are a product type this store does
    /// not sell, and the notes name no other skin).
    /// </summary>
    public static readonly IReadOnlyList<string> NewItemIds = ["champion:60", "skin:60001"];

    /// <summary>Top Sellers. Reconstruction: the server has no sales data behind it; it lists the week's new champion and her skin.</summary>
    public static readonly IReadOnlyList<string> TopSellerIds = ["champion:60", "skin:60001"];
}
