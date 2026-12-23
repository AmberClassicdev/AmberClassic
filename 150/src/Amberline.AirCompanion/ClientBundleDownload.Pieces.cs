using System.Net;
using System.Net.Http.Headers;
using System.Runtime.ExceptionServices;
using Microsoft.Win32.SafeHandles;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner request, 23 December 2026: players far from the server download slowly): the zip in pieces, over four connections at once. One
/// connection's speed is bounded by its distance to the server, so several together can fill more of the player's line. The pieces are taken in the
/// file's order and written in their place in the <c>.part</c>, so its length stays close to what has arrived. What each piece has is kept beside it in
/// <c>.part.map</c>: a Cancel or a stop of the PC continues every piece where it was. A <c>.part</c> without a map (an older version's) is a plain start
/// of the file. Whatever these two files hold, the zip is used only once its SHA-256 matches the pin.
/// </summary>
internal static partial class ClientBundleDownload
{
    internal const int Connections = 4;
    internal const long PieceSize = 32L << 20;

    private static string MapOf(string part) => part + ".map";

    private static void DeleteMap(string part)
    {
        foreach (var file in new[] { MapOf(part), MapOf(part) + ".tmp" })
            try { File.Delete(file); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Fills the <c>.part</c> over <see cref="Connections"/> connections; false, with nothing kept, when the server does not answer the first range with
    /// that range, so the caller takes the whole file over one. The other connections open only after that first answer. A connection that fails
    /// <see cref="Attempts"/> times in a row leaves its piece to the others (a server may allow fewer connections); the download fails with the last one.
    /// </summary>
    private static async Task<bool> FetchPiecesAsync(HttpClient client, Source source, string part, long piece, Meter meter, CancellationToken cancel)
    {
        var pieces = Pieces.Open(part, source, piece);
        meter.Set(pieces.Total);
        if (pieces.Total == source.Size) return true;
        var ranges = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception? failure = null;
        using (var file = File.OpenHandle(part, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read, FileOptions.Asynchronous))
        using (var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel))
        {
            async Task ConnectionAsync()
            {
                var failures = 0;
                while (!stop.IsCancellationRequested && pieces.Take() is { } index)
                    try
                    {
                        await FetchPieceAsync(client, source, file, pieces, index, meter, ranges, stop.Token);
                        failures = 0;
                        // Complete: a connection still waiting for its next try has nothing left to fetch.
                        if (pieces.Total == source.Size) stop.Cancel();
                    }
                    catch (Exception exception)
                    {
                        pieces.Return(index);
                        if (stop.IsCancellationRequested) return;
                        if (exception is RangesIgnoredException && !ranges.Task.IsCompleted || !Passing(exception))
                        {
                            Interlocked.Exchange(ref failure, exception);
                            stop.Cancel();
                            return;
                        }
                        if (++failures == Attempts)
                        {
                            Interlocked.CompareExchange(ref failure, exception, null);
                            return;
                        }
                        try { await Task.Delay(Pause(failures), stop.Token); }
                        catch (OperationCanceledException) { return; }
                    }
            }

            var first = ConnectionAsync();
            await Task.WhenAny(first, ranges.Task);
            if (ranges.Task.IsCompleted) await Task.WhenAll(Enumerable.Range(1, Connections - 1).Select(_ => ConnectionAsync()).Append(first));
            pieces.Save();
        }
        if (pieces.Total == source.Size) return true;
        cancel.ThrowIfCancellationRequested();
        if (failure is RangesIgnoredException && !ranges.Task.IsCompleted)
        {
            File.Delete(part);
            DeleteMap(part);
            return false;
        }
        ExceptionDispatchInfo.Throw(failure!);
        return false;
    }

    private static async Task FetchPieceAsync(HttpClient client, Source source, SafeFileHandle file, Pieces pieces, int index, Meter meter,
        TaskCompletionSource ranges, CancellationToken stop)
    {
        var (from, end) = pieces.Left(index);
        using var stalled = CancellationTokenSource.CreateLinkedTokenSource(stop);
        stalled.CancelAfter(Stall);
        using var request = new HttpRequestMessage(HttpMethod.Get, source.Address);
        request.Headers.Range = new RangeHeaderValue(from, end - 1);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stalled.Token);
        if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.RequestedRangeNotSatisfiable) throw new RangesIgnoredException(source);
        if (response.StatusCode != HttpStatusCode.PartialContent) throw Refusal(source, response);
        var range = response.Content.Headers.ContentRange;
        if (range?.Length is { } size && size != source.Size) throw OtherSize(source, size);
        if (range?.From != from) throw new RangesIgnoredException(source);
        ranges.TrySetResult();
        await using var stream = await response.Content.ReadAsStreamAsync(stalled.Token);
        var buffer = new byte[1 << 18];
        while (from < end)
        {
            stalled.CancelAfter(Stall);
            var read = await stream.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, end - from)), stalled.Token);
            if (read == 0) throw new IOException("The download of a piece of the client bundle ended early.");
            await RandomAccess.WriteAsync(file, buffer.AsMemory(0, read), from, stop);
            from += read;
            pieces.Add(index, read);
            meter.Add(read);
        }
    }

    /// <summary>The server answered a range with something else. After a first good answer this passes for a failed request.</summary>
    private sealed class RangesIgnoredException(Source source) : IOException($"{source.Address.Host} does not send the client bundle in ranges.");

    /// <summary>What each piece of the <c>.part</c> has, from the piece's first byte; every member may be called from any connection.</summary>
    private sealed class Pieces
    {
        private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(2);

        private readonly string map;
        private readonly Source source;
        private readonly long piece;
        private readonly long[] done;
        private readonly bool[] taken;
        private readonly System.Diagnostics.Stopwatch saved = System.Diagnostics.Stopwatch.StartNew();

        private Pieces(string map, Source source, long piece)
        {
            (this.map, this.source, this.piece) = (map, source, piece);
            done = new long[(source.Size + piece - 1) / piece];
            taken = new bool[done.Length];
        }

        /// <summary>The pieces of the <c>.part</c> as its map says, never more than the file holds; a <c>.part</c> or a map of another zip is deleted.</summary>
        public static Pieces Open(string part, Source source, long piece)
        {
            var map = MapOf(part);
            var length = File.Exists(part) ? new FileInfo(part).Length : 0;
            var pieces = length > 0 && File.Exists(map) ? Read(map, source) : null;
            if (length > source.Size || length > 0 && pieces is null && File.Exists(map))
            {
                File.Delete(part);
                DeleteMap(part);
                (length, pieces) = (0, null);
            }
            if (pieces is null)
            {
                pieces = new(map, source, piece);
                Array.Fill(pieces.done, piece);
            }
            for (var i = 0; i < pieces.done.Length; i++)
                pieces.done[i] = Math.Clamp(length - i * pieces.piece, 0, Math.Min(pieces.done[i], pieces.End(i) - i * pieces.piece));
            pieces.Save();
            return pieces;
        }

        /// <summary>The map of <paramref name="source"/>, or null when it is another zip's or cannot be read.</summary>
        private static Pieces? Read(string map, Source source)
        {
            try
            {
                var lines = File.ReadAllLines(map);
                if (lines.Length != 3 || lines[0] != source.Sha256 || !long.TryParse(lines[1], out var piece) || piece <= 0) return null;
                var counts = lines[2].Split(' ');
                if (counts.Length != (source.Size + piece - 1) / piece) return null;
                var pieces = new Pieces(map, source, piece);
                for (var i = 0; i < counts.Length; i++)
                    if (!long.TryParse(counts[i], out pieces.done[i])) return null;
                return pieces;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return null; }
        }

        public long Total { get { lock (done) return done.Sum(); } }

        private long End(int index) => Math.Min((index + 1) * piece, source.Size);

        /// <summary>The first piece that is neither complete nor on another connection, or null.</summary>
        public int? Take()
        {
            lock (done)
                for (var i = 0; i < done.Length; i++)
                    if (!taken[i] && i * piece + done[i] < End(i))
                    {
                        taken[i] = true;
                        return i;
                    }
            return null;
        }

        public void Return(int index) { lock (done) taken[index] = false; }

        /// <summary>What the piece still needs: its next byte's place in the file, and its end.</summary>
        public (long From, long End) Left(int index) { lock (done) return (index * piece + done[index], End(index)); }

        /// <summary>Counts bytes already written to the file; the map follows every two seconds.</summary>
        public void Add(int index, int bytes)
        {
            lock (done)
            {
                done[index] += bytes;
                if (saved.Elapsed >= SaveEvery) Save();
            }
        }

        /// <summary>Writes the map. One that cannot be written only costs time: an older one lists less, and the SHA-256 has the last word.</summary>
        public void Save()
        {
            lock (done)
            {
                saved.Restart();
                try
                {
                    File.WriteAllLines(map + ".tmp", [source.Sha256, piece.ToString(), string.Join(' ', done)]);
                    File.Move(map + ".tmp", map, overwrite: true);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
