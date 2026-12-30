using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Amberline.Server;

namespace Amberline.Host;

/// <summary>
/// NOT RETAIL (Amber Classic, the owner, 30 December 2026): the bug-report file, <c>host/bug-reports.jsonl</c> in the platform's data folder.
/// Each "!bug" chat line of a game becomes one JSON object on one line: <c>id</c>, <c>at</c> (UTC), <c>text</c>, <c>account</c>,
/// <c>champion</c>, <c>map</c>, <c>mode</c>, <c>gameId</c>, <c>gameSeconds</c>, <c>hostVersion</c>; only <c>id</c> and <c>text</c> are
/// always there. The file is only ever appended to, one whole line (UTF-8, ending in \n) per write, and stays readable by other accounts:
/// a bot of the owner's reads it and posts each new line in the Discord bug forum.
/// </summary>
public static class BugReportFile
{
    /// <summary>The file in the platform data folder <paramref name="dataHome"/>.</summary>
    public static string In(string dataHome) => Path.Combine(dataHome, "host", "bug-reports.jsonl");

    // The limits of the 150 game server's BugReport, repeated here: host/ is also built into the 132, which has no such type.
    private const int MinimumLength = 3, MaximumLength = 1000;

    private static readonly object Gate = new();
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The line for <paramref name="report"/>; null when its text is not 3 to 1000 characters.</summary>
    public static string? Line(ManagedBugReport report, Guid gameId, string? hostVersion, Guid id, DateTimeOffset at)
    {
        var text = report.Text?.Trim();
        if (text is null || text.Length < MinimumLength) return null;
        if (text.Length > MaximumLength) text = text[..MaximumLength];
        var line = new JsonObject
        {
            ["id"] = id.ToString(),
            ["at"] = at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture),
            ["text"] = text,
        };
        void Add(string key, string? value) { if (!string.IsNullOrWhiteSpace(value)) line[key] = value; }
        Add("account", report.Account);
        Add("champion", report.Champion);
        Add("map", report.Map);
        Add("mode", report.Mode);
        line["gameId"] = gameId.ToString();
        if (report.GameSeconds is int seconds) line["gameSeconds"] = seconds;
        Add("hostVersion", hostVersion);
        return line.ToJsonString(Options);
    }

    /// <summary>Appends <paramref name="line"/> and a \n to <paramref name="file"/> in one write; a new file is created as rw-r--r--.</summary>
    public static void Append(string file, string line)
    {
        if (line.Contains('\n') || line.Contains('\r')) throw new ArgumentException("A report is one line.", nameof(line));
        var bytes = System.Text.Encoding.UTF8.GetBytes(line + "\n");
        lock (Gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var options = new FileStreamOptions { Mode = FileMode.Append, Access = FileAccess.Write, Share = FileShare.ReadWrite };
            if (!OperatingSystem.IsWindows())
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
            using var stream = new FileStream(file, options);
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
        }
    }
}
