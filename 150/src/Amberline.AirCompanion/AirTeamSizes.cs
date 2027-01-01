namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 1 January 2027: more than three players a team on the Twisted Treeline). AIR 1.70's custom game window
/// offers team sizes up to half of GameMap.totalPlayers, six on either Twisted Treeline and ten on every other map, and its Create button refuses more.
/// So before each start the player tool changes, in the AIR copy, those two tests of CreatePracticeGameController in lib/ClientLibGame.dat: five a team and
/// ten a game on every map. GameMap.totalPlayers itself stays six, and CreatePracticeGameView.onGameMapChanged still selects half of it, so the window opens
/// on 3v3 there. The Platform's side is PlatformStoreCalendar.MaxSlotsOf.
/// The bytes are replaced by as many others, so the methods' jumps stay right. Both methods change or none. A file that is already changed, or whose methods
/// are not 1.70's byte for byte, is left as it is. It never stops a start.
/// </summary>
internal static class AirTeamSizes
{
    internal static readonly string FileName = Path.Combine("lib", "ClientLibGame.dat");
    private const string MethodName = "updateTeamSizes";

    internal sealed record Change(byte[] Stock, int At, byte[] With)
    {
        internal byte[] Changed => [.. Stock[..At], .. With, .. Stock[(At + With.Length)..]];
    }

    internal static readonly Change[] Changes =
    [
        // updateTeamSizes: "size <= game.gameMap.totalPlayers * 0.5" becomes "size <= 5" (pushbyte 5, then nops).
        new(Convert.FromHexString("D0302400D65600805BD5D06620662F2013460000240173D6101B000009D22402A25D0966096604663A0F060000D1D2465C0129D2C073D6D25D09660966046639AE762A76120E000029" +
            "D2D06620662F66382F01A2AE7611C2FFFFD0665DD1615ED066154629002947"), 74, [0x24, 5, 2, 2, 2, 2, 2, 2, 2, 2]),
        // canCreateGame: "game.maxNumPlayers <= game.gameMap.totalPlayers" becomes "game.maxNumPlayers <= 10".
        new(Convert.FromHexString("D030D06620662820AB96762A7612130000295D356635D06620662846360166372403B0762A76120A000029D06620662F20AB96762A76120A000029D06620662D2400AF762A76120F0000" +
            "29D06620662DD06620662F6638AE762A761213000029D06620662D5D096609660466392402A2AE762A761210000029D06620662D5D0966096604663AB07648"), 80,
            [0x24, 10, 2, 2, 2, 2, 2]),
    ];

    internal static string Apply(string airRoot)
    {
        var path = Path.Combine(airRoot, FileName);
        var state = "no " + FileName;
        try
        {
            if (File.Exists(path))
            {
                (var file, state) = WithFiveATeam(File.ReadAllBytes(path));
                if (file is not null)
                {
                    var temporary = path + ".amber";
                    File.WriteAllBytes(temporary, file);
                    File.Move(temporary, path, overwrite: true);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or IndexOutOfRangeException
                                              or ArgumentException or OverflowException) { state = "left as it is (" + exception.Message + ")"; }
        return "five a team on every custom map: " + state;
    }

    internal static (byte[]? File, string State) WithFiveATeam(byte[] swf)
    {
        if (SwfAbc.Holding(swf, MethodName) is not { } abc) return (null, "left as it is (not the 1.70 file)");
        if (Changes.All(change => Find(abc, change.Changed).Length == 1)) return (null, "ready");
        if (Changes.Any(change => Find(abc, change.Stock).Length != 1)) return (null, "left as it is (not the 1.70 methods)");
        var file = swf;
        foreach (var change in Changes)
        {
            var now = SwfAbc.Holding(file, MethodName) ?? throw new InvalidDataException("the rewritten file does not read back");
            var body = Find(now, change.Stock).Single();
            file = now.With([], body, body.CodeStart + change.At, change.With.Length, change.With, stack: 0);
        }
        return SwfAbc.Holding(file, MethodName) is { } after && Changes.All(change => Find(after, change.Changed).Length == 1 && Find(after, change.Stock).Length == 0)
            ? (file, "changed") : throw new InvalidDataException("the rewritten file does not read back");
    }

    private static SwfAbc.Body[] Find(SwfAbc abc, byte[] code) =>
        abc.Bodies.Where(body => !body.Exceptions && abc.Abc[body.CodeStart..body.CodeEnd].SequenceEqual(code)).ToArray();
}
