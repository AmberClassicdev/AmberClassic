namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner request, 19 December 2026): the setup window's download of a new install takes the published client bundle first
/// (<see cref="ClientBundleDownload"/>), then installs it as a chosen client zip (<see cref="PlayerInstall.InstallFromZip"/>). The host's file-by-file
/// download (<see cref="PlayerDownload"/>) stays the fallback: for a line without a pinned bundle, a download of the host's that already started, a drive
/// short of room, and any failure of the bundle before the install has moved anything.
/// </summary>
internal static partial class PlayerInstallWindow
{
    internal sealed partial class InstallWindow
    {
        /// <summary>The bundle failed once in this window: Try again and Continue go on with the host's download.</summary>
        private volatile bool bundleFailed;

        /// <summary>
        /// The line's bundle when the bundle fits this download: a new install of the game and the AIR client, no bundle failure yet, and no download of
        /// the host's already started or put in place in the install folder (that one continues where it stopped).
        /// </summary>
        private ClientBundleDownload.Source? BundleFor(PlayerDownload.Offer offered)
        {
            if (bundleFailed || ClientBundleDownload.ForLine() is not { } bundle) return null;
            bool Lists(string prefix) => offered.Files.Any(entry => entry.Path.StartsWith(prefix, StringComparison.Ordinal));
            if (!Lists("air/") || !Lists("game/")) return null;
            var folder = FolderMove.Full(install);
            if (Directory.Exists(Path.Combine(folder, PlayerDownload.Staging)) || PlayerInstall.Placed(folder, pins).Count > 0)
            {
                PlayerInstall.Log(profile, "bundle: not used: a download from the server is already under way in the install folder");
                return null;
            }
            return bundle;
        }

        /// <summary>
        /// On the worker thread: the bundle's download, then its install into <paramref name="installFolder"/> with the picked 2011 launcher, then the
        /// server's launcher alone when the server shares one and none was picked (the bundle has none). Null hands over to the host's download: the drive
        /// is short of room, the download failed, or the install refused the zip before it moved anything. A cancel throws, and keeps the <c>.part</c>.
        /// </summary>
        private async Task<PlayerInstall.Result?> TryBundleAsync(ClientBundleDownload.Source bundle, PlayerDownload.Offer offered, string installFolder,
            string? picked, IProgress<InstallProgress> report, CancellationToken stop)
        {
            var target = ClientBundleDownload.PathFor(profile, bundle);
            if (!ClientBundleDownload.Room(bundle, target, out var room))
            {
                PlayerInstall.Log(profile, $"bundle: not used: {room}");
                return null;
            }
            string zip;
            try
            {
                PlayerInstall.Log(profile, $"bundle: {bundle.Address} into {target}");
                using var http = ClientBundleDownload.Client();
                zip = await ClientBundleDownload.DownloadAsync(http, bundle, target, report, stop);
            }
            catch (Exception exception) when (!stop.IsCancellationRequested && exception is not OutOfMemoryException)
            {
                PlayerInstall.Log(profile, $"bundle: failed, the download from {name} takes over: {exception}");
                bundleFailed = true;
                return null;
            }
            PlayerInstall.Result result;
            try { result = PlayerInstall.InstallFromZip(profile, zip, installFolder, pins, picked, connection, name, tool, report, stop); }
            catch (Exception exception) when (!stop.IsCancellationRequested && exception is InstallRefusedException or InvalidDataException or IOException &&
                PlayerInstall.ExistingInstall(profile, pins) is null)
            {
                PlayerInstall.Log(profile, $"bundle: its install stopped before anything moved, the download from {name} takes over: {exception}");
                bundleFailed = true;
                return null;
            }
            ClientBundleDownload.Remove(profile, zip);
            PlayerInstall.Log(profile, "bundle: installed; the bundle is deleted");
            if (picked is not null || PlayerDownload.Subset(offered, path => path.StartsWith("launcher/", StringComparison.Ordinal)) is not { Files.Count: > 0 } launcherOnly)
                return result;
            // The bundle has no 2011 launcher: the server's is added as an install set up before its launcher adds it (a few megabytes). The game is
            // installed whatever happens here; a launcher that did not come can be added later from the setup window.
            try
            {
                var kept = PlayerInstall.ExistingInstall(profile, pins) ?? throw new InvalidOperationException("the install has no record");
                var plan = PlayerDownload.Plan(installFolder, launcherOnly, kept, profile, null, pins);
                using var client = PlayerDownload.Client(connection, out var origin);
                await PlayerDownload.DownloadAsync(client, origin, launcherOnly, plan, pins, name, profile.LocalAppData, report, stop);
                return PlayerInstall.Install(profile, plan, connection, name, tool, report, cancel: stop);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                PlayerInstall.Log(profile, $"bundle: the 2011 launcher from {name} was not added: {exception.Message}");
                return result;
            }
        }
    }
}
