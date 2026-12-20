// The 1.0.0.150 line's client bundle for the setup window's download (the shared part is host/src/Amberline.AirCompanion/ClientBundleDownload.cs).
namespace Amberline.AirCompanion;

internal static partial class ClientBundleDownload
{
    /// <summary>
    /// The 1.0.0.150 client bundle (owner, 20 December 2026: the same first-start download as the 1.0.0.132 line, from the same host). Since the owner's
    /// choice of 20 December 2026 (every language in the bundle, the start asks one), the bundle of release 0.1.6 with the ten other language projects
    /// of solution lol_game_client_sln 0.0.0.197 added (fr_FR, es_ES, de_DE, pl_PL, pt_BR, ro_RO, el_GR, ko_KR, tr_TR, en_GB; every file checked by
    /// MD5 against its release manifest): 6,295,797,329 bytes; 45,739 entries, 8,506,521,036 bytes unpacked (the game with its eleven language projects
    /// and voices, the AIR client, the server scripts; no 2011 launcher). The file at this address must be replaced by that one (project files
    /// 150/client-11-langues); whenever the file there differs from the pin, setup takes the host's download.
    /// </summary>
    static partial void LineSource(ref Source? source) => source = new(
        new Uri("https://files.amberclassic.dev/patch-1.0.0.150-client-bundle.zip"),
        6_295_797_329,
        "4BB11B9D43BA1F0D66CED05B6979F1EABACF6F01BAA9E5B4627EA741F67756AB",
        8_506_521_036);
}
