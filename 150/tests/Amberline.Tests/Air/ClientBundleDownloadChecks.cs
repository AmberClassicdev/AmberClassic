using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>
/// Owner request, 19 December 2026 for the 1.0.0.132 line, 20 December 2026 for this one: the setup window's new install takes the published client bundle (ClientBundleDownload) before the
/// host's file-by-file download. The download against a fake host in memory: a whole copy, a connection cut halfway that continues with a range, a host
/// that ignores the range, a copy whose SHA-256 differs (once more from the first byte, then a refusal), a refusal of the host, and a Cancel that keeps
/// the <c>.part</c>. Runs on any OS; nothing leaves the temporary folder.
/// </summary>
public static class ClientBundleDownloadChecks
{
    [Check("server.client-bundle-150-pinned")]
    public static void TheLinePinsThePublishedBundle()
    {
        var source = ClientBundleDownload.ForLine() ?? throw new InvalidOperationException("the 1.0.0.150 line has no client bundle");
        TestAssert.Equal("https://files.amberclassic.dev/150-v2/patch-1.0.0.150-client-bundle.zip", source.Address.AbsoluteUri, "the bundle's address");
        TestAssert.Equal(RetailClients.ClientBundleName, Path.GetFileName(source.Address.AbsolutePath), "the bundle's file name");
        TestAssert.Equal(6_297_009_025L, source.Size, "the bundle's size (0.1.6 with the eleven languages)");
        TestAssert.True(source.Sha256.Length == 64 && source.Sha256.All(char.IsAsciiHexDigit), "the bundle's SHA-256");
        TestAssert.True(source.Unpacked > source.Size, "what the bundle unpacks to");
    }

    /// <summary>
    /// The published bundle itself, opt-in (about 6.3 GB): CLIENT_BUNDLE_DOWNLOAD names an empty folder. The line's pinned bundle is downloaded there with
    /// the setup's own code (a run that is stopped continues), so its size and SHA-256 match the pin; then the setup finds the game and the AIR client in it,
    /// and no 2011 launcher (the server's is added after the install).
    /// </summary>
    [Check("server.client-bundle-150-published", TimeoutSeconds = 3600)]
    public static void ThePublishedBundleMatchesThePin() => PublishedAsync().GetAwaiter().GetResult();

    private static async Task PublishedAsync()
    {
        if (Environment.GetEnvironmentVariable("CLIENT_BUNDLE_DOWNLOAD") is not { Length: > 0 } folder)
        {
            Console.WriteLine("skipped: CLIENT_BUNDLE_DOWNLOAD names no folder");
            return;
        }
        var source = ClientBundleDownload.ForLine()!;
        var target = Path.Combine(folder, Path.GetFileName(source.Address.AbsolutePath));
        using (var client = ClientBundleDownload.Client()) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
        using var archive = System.IO.Compression.ZipFile.OpenRead(target);
        const string top = "patch-1.0.0.150-client-bundle/";
        TestAssert.Equal(new ClientZip.Layout(top + "game/", top + "air/", null), ClientZip.Locate(archive), "the published bundle's game and AIR client");
    }

    [Check("server.client-bundle-download", TimeoutSeconds = 120)]
    public static void TheBundleDownloadsContinuesAndIsChecked() => DownloadAsync().GetAwaiter().GetResult();

    private static async Task DownloadAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-client-bundle-" + Guid.NewGuid().ToString("N"));
        try
        {
            var bytes = RandomNumberGenerator.GetBytes(3_000_000);
            var source = new ClientBundleDownload.Source(new Uri("https://bundle.example.test/patch-1.0.0.150-client-bundle.zip"), bytes.Length,
                Convert.ToHexString(SHA256.HashData(bytes)), 1);
            var target = Path.Combine(root, "client-bundle", "patch-1.0.0.150-client-bundle.zip");

            // A whole copy, in one answer.
            var host = new FakeBundleHost(bytes);
            using (var client = new HttpClient(host)) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
            TestAssert.True(File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes), "the downloaded bundle is the host's");
            TestAssert.False(File.Exists(target + ".part"), "the .part is gone");

            // A complete copy already there is kept and not fetched again.
            host.Requests.Clear();
            using (var client = new HttpClient(host)) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
            TestAssert.Equal(0, host.Requests.Count, "a checked copy was fetched again");
            File.Delete(target);

            // The connection drops after a million bytes: the next attempt asks for the rest with a range and appends it.
            host = new FakeBundleHost(bytes) { CutAfter = 1_000_000 };
            using (var client = new HttpClient(host)) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
            TestAssert.True(File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes), "the continued bundle is the host's");
            TestAssert.Equal(2, host.Requests.Count, "two requests: the cut one and its rest");
            TestAssert.Equal(1_000_000L, host.Requests[1] ?? -1, "the second request continues at the cut");
            File.Delete(target);

            // A .part left from a Cancel, on a host that ignores ranges: the whole file again, from its first byte.
            File.WriteAllBytes(target + ".part", bytes[..500_000]);
            host = new FakeBundleHost(bytes) { IgnoreRange = true };
            using (var client = new HttpClient(host)) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
            TestAssert.True(File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes), "the bundle from a host without ranges is the host's");
            File.Delete(target);

            // A .part of another file: its SHA-256 differs, so it is fetched once more whole, which then matches.
            var other = (byte[])bytes.Clone();
            other[10] ^= 0xFF;
            File.WriteAllBytes(target + ".part", other[..1_500_000]);
            host = new FakeBundleHost(bytes);
            using (var client = new HttpClient(host)) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
            TestAssert.True(File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes), "a .part of another file is replaced");
            TestAssert.Equal(1_500_000L, host.Requests[0] ?? -1, "the first request continued the .part");
            TestAssert.Equal(null, host.Requests[1], "the second request fetched the whole file");
            File.Delete(target);

            // The host sends another file of the same size: refused, nothing kept, so the setup falls back to the host's download.
            host = new FakeBundleHost(other);
            using (var client = new HttpClient(host))
                await Refused<InvalidDataException>(() => ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None), "another file");
            TestAssert.False(File.Exists(target) || File.Exists(target + ".part"), "a file that does not match is kept");

            // The host sends a file of another size: refused at its headers.
            host = new FakeBundleHost(bytes[..2_000_000]);
            using (var client = new HttpClient(host))
                await Refused<InvalidDataException>(() => ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None), "another size");

            // The host has no such file: refused without a retry.
            host = new FakeBundleHost(bytes) { Status = HttpStatusCode.NotFound };
            using (var client = new HttpClient(host))
                await Refused<HttpRequestException>(() => ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None), "a 404");
            TestAssert.Equal(1, host.Requests.Count, "a 404 was asked again");

            // Cancel halfway keeps the .part, and the next download continues it.
            using (var stop = new CancellationTokenSource())
            {
                host = new FakeBundleHost(bytes) { OnRead = done => { if (done >= 1_200_000) stop.Cancel(); } };
                using (var client = new HttpClient(host))
                    await Refused<OperationCanceledException>(() => ClientBundleDownload.DownloadAsync(client, source, target, null, stop.Token), "a cancel");
            }
            var kept = new FileInfo(target + ".part").Length;
            TestAssert.True(kept > 0 && kept < bytes.Length, $"the .part after a cancel holds {kept} bytes");
            host = new FakeBundleHost(bytes);
            using (var client = new HttpClient(host)) await ClientBundleDownload.DownloadAsync(client, source, target, null, CancellationToken.None);
            TestAssert.True(File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes), "the bundle continued after a cancel is the host's");
            TestAssert.Equal(kept, host.Requests[0] ?? -1, "the download after a cancel continues at the .part's end");
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { }
        }
    }

    [Check("server.client-bundle-download-pieces", TimeoutSeconds = 120)]
    public static void TheBundleComesOverFourConnections() => PiecesAsync().GetAwaiter().GetResult();

    /// <summary>
    /// Owner request, 23 December 2026: the zip over four connections. Four at once after the first answer; a Cancel, then only the missing bytes; an older
    /// version's <c>.part</c>; dropped connections; a host that allows one connection; a host without ranges; damaged pieces; the host's refusals.
    /// </summary>
    private static async Task PiecesAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-client-bundle-pieces-" + Guid.NewGuid().ToString("N"));
        try
        {
            const long piece = 300_000;
            var bytes = RandomNumberGenerator.GetBytes(3_000_001);
            var source = new ClientBundleDownload.Source(new Uri("https://bundle.example.test/patch-1.0.0.150-client-bundle.zip"), bytes.Length,
                Convert.ToHexString(SHA256.HashData(bytes)), 1);
            var target = Path.Combine(root, "client-bundle", "patch-1.0.0.150-client-bundle.zip");
            var part = target + ".part";

            async Task Download(PiecesHost host, CancellationToken cancel = default, IProgress<InstallProgress>? progress = null)
            {
                using var client = new HttpClient(host);
                await ClientBundleDownload.DownloadAsync(client, source, target, progress, cancel, piece);
            }
            void Whole(string what)
            {
                TestAssert.True(File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes), what);
                TestAssert.Equal(1, Directory.GetFiles(Path.GetDirectoryName(target)!).Length, what + ": files beside the bundle");
                File.Delete(target);
            }

            // Eleven pieces, each asked for once; the first alone, then four at a time. The bar never goes back and ends at the whole file.
            var host = new PiecesHost(bytes) { Together = ClientBundleDownload.Connections };
            var bar = new Bar();
            await Download(host, progress: bar);
            Whole("the bundle in pieces is the host's");
            TestAssert.Equal(11, host.Requests.Count, "one request for each piece");
            TestAssert.Equal(ClientBundleDownload.Connections, host.Most, "connections at once");
            TestAssert.Equal((0L, piece - 1), host.Requests[0] ?? default, "the first request is the first piece");
            TestAssert.Equal((long)bytes.Length, host.Sent, "bytes the host sent");
            TestAssert.True(bar.Values.SequenceEqual(bar.Values.Order()) && bar.Values[^1] == 100, "the bar goes up to 100");

            // A Cancel in the middle keeps what every connection had; the next download asks for the rest only.
            using (var stop = new CancellationTokenSource())
            {
                host = new PiecesHost(bytes) { Together = ClientBundleDownload.Connections, OnSent = sent => { if (sent >= 1_400_000) stop.Cancel(); } };
                await Refused<OperationCanceledException>(() => Download(host, stop.Token), "a cancel in pieces");
            }
            TestAssert.True(File.Exists(part) && File.Exists(part + ".map"), "a cancel keeps the .part and its map");
            var kept = File.ReadAllLines(part + ".map")[2].Split(' ').Sum(long.Parse);
            TestAssert.True(kept is > 1_000_000 and < 3_000_000, $"the map after a cancel counts {kept} bytes");
            host = new PiecesHost(bytes);
            await Download(host);
            Whole("the bundle continued after a cancel is the host's");
            TestAssert.Equal(bytes.Length - kept, host.Sent, "only the missing bytes are fetched");

            // An older version's .part has no map: it is the start of the file.
            File.WriteAllBytes(part, bytes[..1_000_000]);
            host = new PiecesHost(bytes);
            await Download(host);
            Whole("the bundle continued from an older version's .part is the host's");
            TestAssert.Equal(2_000_001L, host.Sent, "bytes after an older version's .part");

            // The map of another zip: nothing of that .part is used.
            File.WriteAllBytes(part, new byte[1_000_000]);
            File.WriteAllLines(part + ".map", [new string('0', 64), "300000", "300000 300000 300000 100000 0 0 0 0 0 0 0"]);
            host = new PiecesHost(bytes);
            await Download(host);
            Whole("the bundle after another zip's .part is the host's");
            TestAssert.Equal((long)bytes.Length, host.Sent, "bytes after another zip's .part");

            // Five answers drop halfway: their pieces continue where they stopped.
            host = new PiecesHost(bytes) { Drops = 5 };
            await Download(host);
            Whole("the bundle over dropping connections is the host's");
            TestAssert.Equal((long)bytes.Length, host.Sent, "bytes over dropping connections");

            // A host that allows one connection at a time: that one brings everything.
            host = new PiecesHost(bytes) { Allowed = 1 };
            await Download(host);
            Whole("the bundle from a host that allows one connection is the host's");

            // A host without ranges: the first answer is the whole file, so it is taken in one request, whatever .part was there.
            File.WriteAllBytes(part, bytes[..700_000]);
            host = new PiecesHost(bytes) { IgnoreRange = true };
            await Download(host);
            Whole("the bundle from a host without ranges is the host's");
            TestAssert.Equal(2, host.Requests.Count, "the refused range and the whole file");
            TestAssert.Equal(null, host.Requests[1], "the second request has no range");

            // Pieces that do not make the pinned zip: once more in one request, then refused if that does not match either.
            var other = (byte[])bytes.Clone();
            other[2_000_000] ^= 0xFF;
            host = new PiecesHost(bytes) { InRanges = other };
            await Download(host);
            Whole("the bundle after damaged pieces is the host's");
            TestAssert.Equal(null, host.Requests[^1], "the last request after damaged pieces has no range");
            await Refused<InvalidDataException>(() => Download(new PiecesHost(other)), "another file in pieces");
            TestAssert.Equal(0, Directory.GetFiles(Path.GetDirectoryName(target)!).Length, "files kept of another file");

            // Another size, and no such file: refused at the first answer.
            host = new PiecesHost(bytes[..2_000_000]);
            await Refused<InvalidDataException>(() => Download(host), "another size in pieces");
            TestAssert.Equal(1, host.Requests.Count, "requests for another size");
            host = new PiecesHost(bytes) { Status = HttpStatusCode.NotFound };
            await Refused<HttpRequestException>(() => Download(host), "a 404 in pieces");
            TestAssert.Equal(1, host.Requests.Count, "a 404 in pieces was asked again");
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { }
        }
    }

    private sealed class Bar : IProgress<InstallProgress>
    {
        public List<int> Values { get; } = [];
        public void Report(InstallProgress value) { if (value.CanCancel) Values.Add(value.Percent ?? -1); }
    }

    /// <summary>
    /// One file over HTTP in memory, by ranges with both ends. Together: after the first answer, answers wait until that many are open. Drops: that many
    /// answers break off halfway. Allowed: more answers at once get a 503. InRanges: the bytes ranges are cut from, when not the file's.
    /// </summary>
    private sealed class PiecesHost(byte[] file) : HttpMessageHandler
    {
        private readonly TaskCompletionSource together = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int open;
        private long sent;

        public List<(long From, long To)?> Requests { get; } = [];
        public int Most { get; private set; }
        public long Sent => sent;
        public int Together { get; set; }
        public int Drops { get; set; }
        public int Allowed { get; set; } = int.MaxValue;
        public bool IgnoreRange { get; set; }
        public byte[]? InRanges { get; set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public Action<long>? OnSent { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (Requests)
            {
                var asked = request.Headers.Range?.Ranges.Single();
                Requests.Add(asked is null ? null : (asked.From!.Value, asked.To!.Value));
                if (Status != HttpStatusCode.OK) return Task.FromResult(new HttpResponseMessage(Status));
                if (open >= Allowed) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                var ranged = asked is not null && !IgnoreRange;
                var from = ranged ? (int)asked!.From!.Value : 0;
                var end = ranged ? (int)Math.Min(asked!.To!.Value + 1, file.Length) : file.Length;
                var cut = Drops-- > 0 ? from + (end - from) / 2 : end;
                Most = Math.Max(Most, ++open);
                if (open == Together) together.TrySetResult();
                var content = new StreamContent(new Answer(this, ranged ? InRanges ?? file : file, from, end, cut, Together > 0 && Requests.Count > 1));
                content.Headers.ContentLength = end - from;
                if (ranged) content.Headers.ContentRange = new ContentRangeHeaderValue(from, end - 1, file.Length);
                return Task.FromResult(new HttpResponseMessage(ranged ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = content });
            }
        }

        private sealed class Answer(PiecesHost host, byte[] file, int from, int end, int cut, bool waits) : Stream
        {
            private int position = from;
            private bool closed;

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await Task.Delay(1, cancellationToken);
                if (waits || host.Together > 0 && position >= end - 65536) await host.together.Task.WaitAsync(cancellationToken);
                if (position == cut && cut < end) throw new IOException("the connection dropped");
                var n = Math.Min(Math.Min(buffer.Length, 65536), cut - position);
                file.AsMemory(position, n).CopyTo(buffer);
                position += n;
                var total = Interlocked.Add(ref host.sent, n);
                host.OnSent?.Invoke(total);
                return n;
            }

            protected override void Dispose(bool disposing)
            {
                if (!closed) lock (host.Requests) host.open--;
                closed = true;
                base.Dispose(disposing);
            }

            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => position; set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }

    private static async Task Refused<TException>(Func<Task> action, string what) where TException : Exception
    {
        try { await action(); }
        catch (TException) { return; }
        throw new InvalidOperationException($"{what} was not refused with {typeof(TException).Name}");
    }

    /// <summary>One file over HTTP in memory: ranges (unless ignored), a cut after some bytes (the first answer only), a fixed status. Requests holds each one's range start (null: whole).</summary>
    private sealed class FakeBundleHost(byte[] file) : HttpMessageHandler
    {
        public List<long?> Requests { get; } = [];
        public long? CutAfter { get; set; }
        public bool IgnoreRange { get; set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public Action<long>? OnRead { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var from = request.Headers.Range?.Ranges.Single().From;
            Requests.Add(from);
            if (Status != HttpStatusCode.OK) return Task.FromResult(new HttpResponseMessage(Status));
            var start = IgnoreRange || from is null ? 0 : from.Value;
            var cut = Requests.Count == 1 ? CutAfter : null;
            var content = new StreamContent(new Source(file, (int)start, cut, OnRead));
            content.Headers.ContentLength = file.Length - start;
            var response = new HttpResponseMessage(start > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = content };
            if (start > 0) content.Headers.ContentRange = new ContentRangeHeaderValue(start, file.Length - 1, file.Length);
            return Task.FromResult(response);
        }

        /// <summary>The file from <c>start</c>, in pieces of 64 KB; past <c>cut</c> bytes of the file it throws as a dropped connection does.</summary>
        private sealed class Source(byte[] file, int start, long? cut, Action<long>? onRead) : Stream
        {
            private int position = start;
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (cut is { } at && position >= at) throw new IOException("the connection dropped");
                var n = Math.Min(Math.Min(count, 65536), file.Length - position);
                if (cut is { } limit) n = (int)Math.Min(n, limit - position);
                Array.Copy(file, position, buffer, offset, n);
                position += n;
                onRead?.Invoke(position);
                return n;
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => position; set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
