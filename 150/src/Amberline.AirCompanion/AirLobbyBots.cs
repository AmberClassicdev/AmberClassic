namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 23 December 2026: bots can be added in any custom game). AIR 1.70 shows a custom lobby's owner the
/// "Add Bot" button when GameMap.canAddBotsToMap says so: maps 1, 2, 6, 8 and 10, so not the Proving Grounds' ARAM (7) nor the old Twisted Treeline (4).
/// The Platform takes a bot on every map it offers (PlatformGames.AddBot). So before each start the player tool changes, in the AIR copy, the one
/// caller of that method, TeamSelectionController.computeCanAddBotsToGame in lib/ClientLibGame.dat: a lobby with a map, seen by its owner, takes bots.
/// The four bytes of the call are replaced by four others, so the method's jumps stay right. GameMap itself is in lib/ClientLibDomain.dat, whose size
/// tells a whole AIR copy (<see cref="CompanionLine.AirFiles"/>): that file is not touched. A file that is already changed, or whose method is not
/// 1.70's byte for byte, is left as it is. It never stops a start.
/// </summary>
internal static class AirLobbyBots
{
    internal static readonly string FileName = Path.Combine("lib", "ClientLibGame.dat");
    private const string MethodName = "canAddBotsToMap";

    /// <summary>return (masterGameController.gameMap &amp;&amp; isOwner) ? masterGameController.gameMap.canAddBotsToMap() : false, as 1.70 compiled it.</summary>
    private static readonly byte[] Stock = Convert.FromHexString("D030D0662F663B7612160000D0663D762A76120B000029D0662F663B4698020076482748");
    private const int CallAt = 28;
    /// <summary>In place of callproperty canAddBotsToMap(0), which takes the map off the stack and leaves its answer: pop, pushtrue, nop, nop.</summary>
    private static readonly byte[] Always = [0x29, 0x26, 0x02, 0x02];

    internal static string Apply(string airRoot)
    {
        var path = Path.Combine(airRoot, FileName);
        var state = "no " + FileName;
        try
        {
            if (File.Exists(path))
            {
                (var file, state) = WithBotsOnEveryMap(File.ReadAllBytes(path));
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
        return "add-bot button on every custom map: " + state;
    }

    internal static (byte[]? File, string State) WithBotsOnEveryMap(byte[] swf)
    {
        if (SwfAbc.Holding(swf, MethodName) is not { } abc) return (null, "left as it is (not the 1.70 file)");
        byte[] changed = [.. Stock[..CallAt], .. Always, .. Stock[(CallAt + Always.Length)..]];
        if (Find(abc, changed).Length == 1) return (null, "ready");
        if (Find(abc, Stock) is not [var body]) return (null, "left as it is (not the 1.70 method)");
        var file = abc.With([], body, body.CodeStart + CallAt, Always.Length, Always, stack: 0);
        return SwfAbc.Holding(file, MethodName) is { } after && Find(after, changed).Length == 1 && Find(after, Stock).Length == 0
            ? (file, "changed") : throw new InvalidDataException("the rewritten file does not read back");
    }

    private static SwfAbc.Body[] Find(SwfAbc abc, byte[] code) =>
        abc.Bodies.Where(body => !body.Exceptions && abc.Abc[body.CodeStart..body.CodeEnd].SequenceEqual(code)).ToArray();
}
