// The 1.0.0.132 line's client bundle for the setup window's download (the shared part is host/src/Amberline.AirCompanion/ClientBundleDownload.cs).
// The 1.0.0.126 line has no such file, so its setup keeps the host's file-by-file download alone.
namespace Amberline.AirCompanion;

internal static partial class ClientBundleDownload
{
    /// <summary>
    /// The published 1.0.0.132 client bundle (owner, 19 December 2026). Read on 19 December 2026: 2,786,735,047 bytes, Last-Modified 16 December 2026
    /// 22:04:57 GMT, ranges accepted; 30,805 files, 4,267,293,557 bytes unpacked (game 26,262 files, AIR client 4,543, no 2011 launcher); its
    /// <c>League of Legends.exe</c> and <c>LolClient.exe</c> have the pinned SHA-256s (<see cref="RetailClients.GameExecutableSha256"/>,
    /// <see cref="RetailClients.LolClientSha256"/>). A new file at this address no longer matches, and setup then takes the host's download.
    /// </summary>
    static partial void LineSource(ref Source? source) => source = new(
        new Uri("https://files.amberclassic.dev/patch-1.0.0.132-client-bundle.zip"),
        2_786_735_047,
        "FAE198CC1EB0E3B34D91FB855B44FF401EF111D90C18EA4377C7357FABDE9277",
        4_267_293_557);
}
