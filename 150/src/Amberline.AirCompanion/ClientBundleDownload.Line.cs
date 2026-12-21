// The 1.0.0.150 line's client bundle for the setup window's download (the shared part is host/src/Amberline.AirCompanion/ClientBundleDownload.cs).
namespace Amberline.AirCompanion;

internal static partial class ClientBundleDownload
{
    /// <summary>
    /// The 1.0.0.150 client bundle (owner, 20 December 2026: the same first-start download as the 1.0.0.132 line, from the same host). Since the owner's
    /// choice of 20 December 2026 (every language in the bundle, the start asks one), the bundle of release 0.1.6 with the ten other language projects
    /// of solution lol_game_client_sln 0.0.0.197 added (fr_FR, es_ES, de_DE, pl_PL, pt_BR, ro_RO, el_GR, ko_KR, tr_TR, en_GB; every file checked by
    /// MD5 against its release manifest): 6,297,009,025 bytes (the English bundle with the ten packs of files.amberclassic.dev/150-langues added); 45,739 entries, 8,506,521,036 bytes unpacked (the game with its eleven language projects
    /// and voices, the AIR client, the server scripts; no 2011 launcher). The old English-only bundle stays at its own address for the 0.1.21 app; whenever the file there differs from the pin, setup takes the host's download.
    /// </summary>
    static partial void LineSource(ref Source? source) => source = new(
        new Uri("https://files.amberclassic.dev/150-v2/patch-1.0.0.150-client-bundle.zip"),
        6_297_009_025,
        "9E86528CDB47CECA602FE993DA5A99429721469EA4CCBBA3DFDC7B332D137D95",
        8_506_521_036);
}
