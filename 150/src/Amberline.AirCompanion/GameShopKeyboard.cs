using System.ComponentModel;
using System.Diagnostics;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner's ask of 27 December 2026): the keyboard for the item shop's search box (<see cref="ItemShopSearch"/>), given in the memory
/// of the game this tool has just started. <c>League of Legends.exe</c> on the disk stays Riot's, byte for byte.
/// <para>The 1.0.0.150 game sends its keys to the chat's movie only, and its shortcuts read them too. Our code (<c>tools/item-shop-search</c>)
/// goes in the free bytes after the game's own, and six addresses lead to it. A click in the box makes the shop the movie that gets the keys, and
/// puts the game in the mode it uses while the player writes in the chat, without shortcuts. Both go back when the player clicks elsewhere,
/// presses Enter or Escape, or when the shop closes, the chat opens or the game ends.</para>
/// Bytes that are not the expected ones are left alone, and nothing here ever stops a start.
/// </summary>
internal static class GameShopKeyboard
{
    /// <param name="Address">Where the game holds the address of one of its functions.</param>
    /// <param name="Stock">Riot's function.</param>
    /// <param name="Entry">Our function, from the start of <see cref="Code"/>.</param>
    internal sealed record Pointer(uint Address, uint Stock, uint Entry);

    internal const uint CodeAddress = 0xA1A100;   // Riot's code ends at 0xA1A0BC, its last memory page at 0xA1B000

    /// <summary>In writing order. The shop's frame, which alone takes the keyboard, comes last: a write that stops halfway changes nothing.</summary>
    internal static readonly IReadOnlyList<Pointer> Pointers =
    [
        new(0xAEEC64, 0x4A2080, 20),   // the shop is destroyed
        new(0xAEEC94, 0x896C60, 25),   // it closes
        new(0xAEEC7C, 0x8D43A0, 15),   // a key goes up
        new(0xAEEC80, 0x8D42D0, 10),   // a key goes down
        new(0x898844, 0x895E20, 0),    // the movie's command Press_currentItem, which does nothing in Riot's game
        new(0xAEEC8C, 0x8991F0, 5),    // the shop's frame
    ];

    /// <summary>Changes a game just started. Returns the words for the start's log.</summary>
    internal static string Apply(Process game)
    {
        if (!OperatingSystem.IsWindows()) return "shop search: no keyboard (not Windows)";
        try
        {
            using var memory = GameMemory.Open(game);
            if (FirstUnexpected(memory.Read) is { } other) return $"shop search: no keyboard (other bytes at 0x{other:x})";
            memory.Write(CodeAddress, Code);
            foreach (var pointer in Pointers) memory.Write(pointer.Address, BitConverter.GetBytes(CodeAddress + pointer.Entry));
            return "shop search: keyboard ready";
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or EntryPointNotFoundException)
        {
            return $"shop search: no keyboard ({exception.Message})";
        }
    }

    /// <summary>The first address that does not hold what Riot's game does, or null when all of them do.</summary>
    internal static uint? FirstUnexpected(Func<uint, int, byte[]> read)
    {
        if (read(CodeAddress, Code.Length).AsSpan().ContainsAnyExcept((byte)0)) return CodeAddress;
        return Pointers.FirstOrDefault(pointer => BitConverter.ToUInt32(read(pointer.Address, 4)) != pointer.Stock)?.Address;
    }

    /// <summary>shop-keyboard.asm, assembled for <see cref="CodeAddress"/>.</summary>
    internal static readonly byte[] Code = Convert.FromBase64String(
        "6RkAAADpQAAAAOm+AQAA6WkCAADpgQIAAOmnAgAAi0QkCIXAdBKKADwxdAQ8MHUIg+ABowDo9ArHBQzo9AoBAAAAuAEAAADCCABgic6DPQTo9AoAdRqDPQDo9AoAdCfHBQzo" +
        "9AoBAAAA6H4AAADrFuhBAAAAdA/o1AAAAMcFDOj0CgEAAACDPQzo9AoAdCHHBQzo9AoAAAAAoQTo9AqDwDCjEOj0Crjmo6EA6AgBAABh6Trw5/+DPQDo9AoAdCmAvqgCAAAA" +
        "dCCDPYDe8QIAdRehLB3nADlwHHUNoUSx8gKDuDwCAAACw4PIAcPHBQDo9AoAAAAAgL6oAgAAAHRQgz2A3vECAHVHix0sHecAhdt0PYsVRLHyAoXSdDODujwCAAABdSqLQxw5" +
        "8HQjowjo9AqJcxxqAuhkAAAAxwUA6PQKAQAAAMcFBOj0CgEAAADDxwUA6PQKAAAAAMcFBOj0CgAAAAChLB3nAIXAdA45cBx1CYsVCOj0ColQHIM9gN7xAgB1GosVRLHyAoXS" +
        "dBCDujwCAAACdQdqAegBAAAAw4sNRLHyAosB/1AEicGLEP90JAT/UizCBABXi34Ihf90C2gQ6PQKUOiFi6X/X8ODPQTo9AoAdH2hLB3nADlIHHVzU1ZXVYnOi0QkFGoAagBq" +
        "AGoAieFR/3BI6EMF3P+DxAiLfCQEi2wkCCn90e10KIP9AnYFvQIAAAAPtgdHjUj/g/l/cw/oLwAAALj3o6EA6IX///9NdeKLRCQEhcB0CVDo2hvU/4PEBIPEEF1fXluwAcIE" +
        "AOl4n+v/V7sKAAAAMckx0vfzg8IwUkGFwHXzvxDo9ApaiBdH4vrGBwBfw4M9BOj0CgB0D6EsHecAOUgcdQWwAcIEAOkGoOv/gz0E6PQKAHQJYInO6KX+//9hxwUA6PQKAAAA" +
        "AMcFDOj0CgAAAADpu3yo/4M9BOj0CgB0E2CJzuh6/v//YccFDOj0CgEAAADpesjn/2FtYmVyU2VhcmNoU3RhdGUAYW1iZXJTZWFyY2hLZXkA");
}
