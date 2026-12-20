// The 1.0.0.150 line's client bundle for the setup window's download (the shared part is host/src/Amberline.AirCompanion/ClientBundleDownload.cs).
namespace Amberline.AirCompanion;

internal static partial class ClientBundleDownload
{
    /// <summary>
    /// The 1.0.0.150 client bundle of release 0.1.6 (owner, 20 December 2026: the same first-start download as the 1.0.0.132 line, from the same host).
    /// Hashed from the project's copy on 20 December 2026: 2,610,703,841 bytes; 44,404 entries, 4,519,497,436 bytes unpacked (the game with its
    /// English language project and voices, the AIR client, the server scripts; no 2011 launcher). Not yet published at this address when this was
    /// written (it answered 404): until the owner puts the file there, and whenever the file there differs from the pin, setup takes the host's download.
    /// </summary>
    static partial void LineSource(ref Source? source) => source = new(
        new Uri("https://files.amberclassic.dev/patch-1.0.0.150-client-bundle.zip"),
        2_610_703_841,
        "7A25847D79F761C05BB40DB27EE05FB984B19F39DC84C36B6DC47A1F26C329AA",
        4_519_497_436);
}
