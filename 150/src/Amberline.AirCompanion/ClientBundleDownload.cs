using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner request, 19 December 2026: the first install took too long file by file): a new install's game and AIR client come from the
/// published client bundle (one zip, <see cref="ClientZip"/>) instead of the host's <c>/files</c> list, which fetches tens of thousands of small files
/// a few at a time from the host's own connection. The bundle's address, size and SHA-256 are pinned per patch line (<see cref="LineSource"/>, in the
/// line's <c>ClientBundleDownload.Line.cs</c>); a line without one keeps the file-by-file download alone. The zip goes to the player's own folder as
/// <c>.part</c>, over four connections at once (<c>ClientBundleDownload.Pieces.cs</c>) or one when the server sends no ranges, continues where it
/// stopped (a Cancel, a dropped connection), and keeps its name only once its size and SHA-256 match the pin. The install then takes it as a zip the
/// player chose (<see cref="PlayerInstall.InstallFromZip"/>), and the zip is deleted after the install.
/// Any failure of the download falls back to the host's file-by-file download (the setup window decides).
/// </summary>
internal static partial class ClientBundleDownload
{
    /// <summary>The pinned bundle: where it is, its size in bytes, its SHA-256 (hex), and what the install unpacks from it at most (bytes),
    /// and what the bar calls it.</summary>
    internal sealed record Source(Uri Address, long Size, string Sha256, long Unpacked, string Name = "the game");

    /// <summary>The line's bundle; a line that has no file of its own leaves it null.</summary>
    static partial void LineSource(ref Source? source);

    /// <summary>This line's pinned bundle, or null when the line has none.</summary>
    internal static Source? ForLine()
    {
        Source? source = null;
        LineSource(ref source);
        return source;
    }

    private const int Attempts = 8;
    private static readonly TimeSpan Stall = TimeSpan.FromSeconds(60);

    /// <summary>Where the bundle is kept while it downloads and until the install has used it: the player tool's own folder, under <c>client-bundle</c>.</summary>
    internal static string PathFor(PlayerProfile profile, Source source) =>
        Path.Combine(profile.PlayerFolder, "client-bundle", Path.GetFileName(source.Address.AbsolutePath));

    /// <summary>A plain HTTPS client for the bundle's host (the server's pinned client is for the server only). No overall timeout: the stall timer stops a dead transfer.</summary>
    internal static HttpClient Client() => new(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(30), AutomaticDecompression = DecompressionMethods.None })
    { Timeout = Timeout.InfiniteTimeSpan };

    /// <summary>
    /// Whether the drive of <paramref name="target"/> has room for the rest of the bundle and for what the install unpacks from it. The file-by-file
    /// download needs less, so a drive that is short of room takes that one instead.
    /// </summary>
    internal static bool Room(Source source, string target, out string why)
    {
        var part = target + ".part";
        var have = File.Exists(target) ? source.Size : File.Exists(part) ? Math.Min(new FileInfo(part).Length, source.Size) : 0;
        var needed = source.Size - have + source.Unpacked;
        try
        {
            var free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(target))!).AvailableFreeSpace;
            why = $"{FolderMove.Gigabytes(free)} GB free, the client bundle needs {FolderMove.Gigabytes(needed)} GB";
            return free >= needed;
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException)
        {
            why = exception.Message;
            return false;
        }
    }

    /// <summary>
    /// Downloads the bundle to <paramref name="target"/> and returns it once its size and SHA-256 match <paramref name="source"/>. A complete copy already
    /// there is kept; a <c>.part</c> continues. A file larger than one <paramref name="piece"/> comes over several connections, unless the server ignores
    /// ranges. A copy put together from several requests that does not match is fetched once more from its first byte, in one request (the file on the
    /// server may have changed in between). Cancel keeps the <c>.part</c>. A copy that still does not match, or a refusal of the server, throws: the caller
    /// falls back to the host's download.
    /// </summary>
    internal static async Task<string> DownloadAsync(HttpClient client, Source source, string target, IProgress<InstallProgress>? progress,
        CancellationToken cancel, long piece = PieceSize)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (File.Exists(target))
        {
            if (new FileInfo(target).Length == source.Size && Matches(target, source, progress, cancel)) return target;
            File.Delete(target);
        }
        var part = target + ".part";
        var meter = new Meter(progress, source.Size, source.Address.Host, source.Name);
        for (var again = false; ; again = true)
        {
            var several = !again && source.Size > piece && await FetchPiecesAsync(client, source, part, piece, meter, cancel);
            if (!several) several = await FetchWholeAsync(client, source, part, meter, cancel);
            if (Matches(part, source, progress, cancel))
            {
                File.Move(part, target, overwrite: true);
                DeleteMap(part);
                return target;
            }
            File.Delete(part);
            DeleteMap(part);
            if (!several || again) throw new InvalidDataException($"The client bundle from {source.Address.Host} does not match its pinned SHA-256.");
        }
    }

    /// <summary>The <c>.part</c> over one connection, from its end; true when it was put together from more than one request.</summary>
    private static async Task<bool> FetchWholeAsync(HttpClient client, Source source, string part, Meter meter, CancellationToken cancel)
    {
        for (var attempt = 1; ; attempt++)
        {
            var have = File.Exists(part) ? new FileInfo(part).Length : 0;
            if (have > source.Size)
            {
                File.Delete(part);
                have = 0;
            }
            var resumed = have > 0;
            meter.Set(have);
            try
            {
                if (have < source.Size)
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, source.Address);
                    if (resumed) request.Headers.Range = new RangeHeaderValue(have, null);
                    using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
                    var partial = resumed && response.StatusCode == HttpStatusCode.PartialContent && response.Content.Headers.ContentRange?.From == have;
                    if (!partial && response.StatusCode != HttpStatusCode.OK) throw Refusal(source, response);
                    if (!partial) meter.Set(have = 0);
                    if (response.Content.Headers.ContentLength is { } length && have + length != source.Size) throw OtherSize(source, have + length);
                    await using var file = new FileStream(part, partial ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
                    await using var stream = await response.Content.ReadAsStreamAsync(cancel);
                    using var stalled = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                    var buffer = new byte[1 << 20];
                    while (true)
                    {
                        stalled.CancelAfter(Stall);
                        var read = await stream.ReadAsync(buffer, stalled.Token);
                        if (read == 0) break;
                        if (have + read > source.Size) throw new InvalidDataException("The server sent more than the pinned size of the client bundle.");
                        await file.WriteAsync(buffer.AsMemory(0, read), cancel);
                        meter.Set(have += read);
                    }
                    if (have != source.Size) throw new IOException("The download of the client bundle ended early.");
                    resumed = partial;
                }
                return resumed;
            }
            catch (Exception exception) when (!cancel.IsCancellationRequested && attempt < Attempts && Passing(exception))
            {
                await Task.Delay(Pause(attempt), cancel);
            }
        }
    }

    /// <summary>Whether a failed request is worth another try: a dropped or stalled connection, a busy or failing server.</summary>
    private static bool Passing(Exception exception) => exception is IOException or OperationCanceledException or
        HttpRequestException { StatusCode: null or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError };

    private static TimeSpan Pause(int attempt) => TimeSpan.FromSeconds(Math.Min(30, 1 << attempt));

    private static HttpRequestException Refusal(Source source, HttpResponseMessage response) =>
        new($"{source.Address.Host} answered HTTP {(int)response.StatusCode} for the client bundle.", null, response.StatusCode);

    private static InvalidDataException OtherSize(Source source, long size) =>
        new($"{source.Address.Host} sends a client bundle of {size} bytes; the pinned one has {source.Size}.");

    /// <summary>Deletes the bundle and its <c>.part</c> (after the install used it); a file that cannot be deleted only goes to the log.</summary>
    internal static void Remove(PlayerProfile profile, string target)
    {
        foreach (var file in new[] { target, target + ".part", MapOf(target + ".part") })
            try { File.Delete(file); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            { PlayerInstall.Log(profile, $"bundle: {file} could not be deleted ({exception.Message})"); }
        try { Directory.Delete(Path.GetDirectoryName(target)!); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Whether the file has the pinned size and SHA-256; the check shows on the bar (a few gigabytes take a while).</summary>
    private static bool Matches(string path, Source source, IProgress<InstallProgress>? progress, CancellationToken cancel)
    {
        if (new FileInfo(path).Length != source.Size) return false;
        progress?.Report(new("Checking the downloaded client bundle…"));
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20);
        var buffer = new byte[1 << 20];
        for (int read; (read = file.Read(buffer)) > 0;)
        {
            cancel.ThrowIfCancellationRequested();
            sha.AppendData(buffer, 0, read);
        }
        return string.Equals(Convert.ToHexString(sha.GetHashAndReset()), source.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The bar of the download: bytes done of all, reported at most ten times a second and at the end.</summary>
    private sealed class Meter(IProgress<InstallProgress>? progress, long total, string host, string name)
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private TimeSpan reported = TimeSpan.FromDays(-1);
        private long last;

        /// <summary>Adds bytes that arrived on one of several connections.</summary>
        public void Add(long bytes) { lock (clock) Set(last + bytes); }

        public void Set(long done)
        {
            last = done;
            if (progress is null || (done != total && clock.Elapsed - reported < TimeSpan.FromMilliseconds(100))) return;
            reported = clock.Elapsed;
            progress.Report(new($"Downloading {name} from {host}: {FolderMove.Gigabytes(done)} of {FolderMove.Gigabytes(total)} GB",
                total <= 0 ? 100 : (int)Math.Clamp(done * 100 / total, 0, 100), CanCancel: true));
        }
    }
}
