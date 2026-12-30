using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Amberline.Core;
using Amberline.Data;
using Amberline.Host;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Server;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL (Amber Classic, the owner, 30 December 2026): "!bug" in the in-game chat.</summary>
public static class BugReportChecks
{
    [Check("server.bug-report-chat")]
    public static void BugLinesReachOnlyTheirAuthorAndTheSink()
    {
        var runtime = TwoSeats();
        var reports = new List<BugReport>();
        runtime.Session.BugReported = reports.Add;

        void Expect(string line, string reply)
        {
            var output = Send(runtime, 1, line);
            TestAssert.Equal(1, output.Count, $"{line}: one packet");
            TestAssert.Equal(1L, output[0].ConnectionId, $"{line}: to the author only");
            TestAssert.Equal(reply, ReadChatText(output[0].Packet.Plaintext.Span), line);
        }

        Expect("!bug Riven E marche pas", "Bug report sent, thanks.");
        Expect("!BUG  Zed R", "Bug report sent, thanks.");
        // No wait between two reports (the owner refused one of 2 minutes).
        Expect("!Bug Zed R", "Bug report sent, thanks.");
        Expect("!bug ab", "Bug report not sent: write at least 3 characters after !bug.");
        Expect("!bug", "Bug report not sent: write at least 3 characters after !bug.");
        Expect("!bug     ", "Bug report not sent: write at least 3 characters after !bug.");
        TestAssert.Equal(3, reports.Count, "the short ones are not reported");
        TestAssert.Equal("Riven E marche pas", reports[0].Text);
        TestAssert.Equal("Zed R", reports[1].Text);
        TestAssert.Equal("Local", reports[0].Account);
        TestAssert.Equal("Annie", reports[0].Champion);
        TestAssert.Equal("Summoner's Rift", reports[0].Map);
        TestAssert.Equal("CLASSIC", reports[0].Mode);
        // This harness sends no HUD clock, so the game time is unknown here; the real client run shows it.
        TestAssert.True(reports[0].GameSeconds is null or >= 0);

        // A team line is kept from the team too; UTF-8 text stays as it was typed.
        var team = runtime.Session.Receive(1, ChatPackets.Channel, runtime.Cipher.Encrypt(
            ChatPackets.Envelope(1, true, Encoding.UTF8.GetBytes("!bug é marche pas")).Plaintext.Span));
        TestAssert.Equal(1, team.Count);
        TestAssert.Equal(1L, team[0].ConnectionId);
        TestAssert.Equal("é marche pas", reports[^1].Text);

        // A seat without cheats reports too; other chat is relayed to both seats as before.
        var other = Send(runtime, 2, "!bug Ashe W");
        TestAssert.Equal(1, other.Count);
        TestAssert.Equal(2L, other[0].ConnectionId);
        TestAssert.Equal("Tunnel", reports[^1].Account);
        var chat = Send(runtime, 1, "bug !bug");
        TestAssert.Equal(2, chat.Count, "a line that does not start with !bug is chat");

        // A server no platform started collects nothing, and says so.
        runtime.Session.BugReported = null;
        Expect("!bug Riven E", "Bug reports are not collected on this server.");
        TestAssert.Equal(5, reports.Count);
    }

    [Check("host.bug-report-file")]
    public static void BugFileLinesAreWholeAndAppended()
    {
        var folder = Path.Combine(Path.GetTempPath(), "amberline-bug-" + Guid.NewGuid().ToString("N"));
        try
        {
            var file = BugReportFile.In(folder);
            TestAssert.Equal(Path.Combine(folder, "host", "bug-reports.jsonl"), file);
            var game = Guid.NewGuid();
            var at = new DateTimeOffset(2026, 12, 30, 10, 45, 7, TimeSpan.Zero);
            var report = new ManagedBugReport("Riven E \"marche\" pas é", "Local", "Riven", "Summoner's Rift", "CLASSIC", 754);
            var line = BugReportFile.Line(report, game, "0.1.14", Guid.Empty, at)!;
            BugReportFile.Append(file, line);
            BugReportFile.Append(file, BugReportFile.Line(new ManagedBugReport("Zed R", null, null, null, null, null), game, null, Guid.Empty, at)!);
            TestAssert.True(BugReportFile.Line(report with { Text = " ab " }, game, null, Guid.Empty, at) is null, "under 3 characters");
            TestAssert.Equal(1000, JsonDocument.Parse(BugReportFile.Line(report with { Text = new string('x', 1500) }, game, null, Guid.Empty, at)!)
                .RootElement.GetProperty("text").GetString()!.Length);

            var bytes = File.ReadAllBytes(file);
            TestAssert.Equal((byte)'\n', bytes[^1], "ends with a newline");
            var lines = Encoding.UTF8.GetString(bytes).Split('\n');
            TestAssert.Equal(3, lines.Length, "two lines and the empty rest");
            using var first = JsonDocument.Parse(lines[0]);
            var root = first.RootElement;
            TestAssert.Equal(Guid.Empty.ToString(), root.GetProperty("id").GetString());
            TestAssert.Equal("2026-12-30T10:45:07Z", root.GetProperty("at").GetString());
            TestAssert.Equal("Riven E \"marche\" pas é", root.GetProperty("text").GetString());
            TestAssert.True(lines[0].Contains("é", StringComparison.Ordinal), "UTF-8 as typed, not escaped");
            TestAssert.Equal("Local", root.GetProperty("account").GetString());
            TestAssert.Equal("Riven", root.GetProperty("champion").GetString());
            TestAssert.Equal("Summoner's Rift", root.GetProperty("map").GetString());
            TestAssert.Equal("CLASSIC", root.GetProperty("mode").GetString());
            TestAssert.Equal(game.ToString(), root.GetProperty("gameId").GetString());
            TestAssert.Equal(754, root.GetProperty("gameSeconds").GetInt32());
            TestAssert.Equal("0.1.14", root.GetProperty("hostVersion").GetString());
            using var second = JsonDocument.Parse(lines[1]);
            TestAssert.False(second.RootElement.TryGetProperty("account", out _), "an unknown field is left out");
            TestAssert.False(second.RootElement.TryGetProperty("hostVersion", out _));
            if (!OperatingSystem.IsWindows())
                TestAssert.True(File.GetUnixFileMode(file).HasFlag(UnixFileMode.OtherRead), "readable by the other accounts");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
    }

    private static IReadOnlyList<SessionOutboundPacket> Send(MatchRuntime runtime, long connection, string line) =>
        runtime.Session.Receive(connection, ChatPackets.Channel, runtime.Cipher.Encrypt(
            ChatPackets.Envelope((uint)connection, false, Encoding.UTF8.GetBytes(line)).Plaintext.Span));

    private static MatchRuntime TwoSeats()
    {
        var roster = new[]
        {
            new SessionParticipantDefinition(1, 1, "Local", "Annie", Team.Order, CanCheat: true),
            new SessionParticipantDefinition(2, 2, "Tunnel", "Ashe", Team.Chaos, CanCheat: false),
        };
        var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, solo: false,
            readySettleSeconds: 0.0, roster: roster);
        runtime.World.Clock.SetVirtual(0.0);
        foreach (var seat in new long[] { 1, 2 })
        {
            TestAssert.True(runtime.Session.Authenticate(seat, runtime.Session.BuildKeyCheck((ulong)seat)) is not null);
            runtime.Session.Spawn(seat);
            TestAssert.True(runtime.Session.MarkReady(seat));
        }
        TestAssert.True(runtime.Session.Start());
        return runtime;
    }

    private static string ReadChatText(ReadOnlySpan<byte> payload)
    {
        var length = BinaryPrimitives.ReadInt32LittleEndian(payload[8..12]);
        return Encoding.ASCII.GetString(payload.Slice(12, length));
    }
}
