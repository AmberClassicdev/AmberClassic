using System.Security.Cryptography;
using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL: the item shop's search box, its movie (<see cref="ItemShopSearch"/>) and its keyboard (<see cref="GameShopKeyboard"/>).</summary>
public static class ItemShopSearchChecks
{
    /// <summary>
    /// Needs the player's game files (GAME_DATA_ROOT, the release folder) and the new tag: from the folder AMBERLINE_SERVER_PARTS names, else from the
    /// file host.
    /// </summary>
    [Check("air.p150-shop-search-changes-only-the-stock-movie")]
    public static void ChangesOnlyTheStockMovie()
    {
        var release = Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? throw new InvalidOperationException("GAME_DATA_ROOT is not set");
        byte[] Part(string name, string sha) => Environment.GetEnvironmentVariable("AMBERLINE_SERVER_PARTS") is { Length: > 0 } parts
            ? ServerPart.Checked(name, File.ReadAllBytes(Path.Combine(parts, name)), sha) : ServerPart.Fetch(name, sha);
        static byte[] NotAsked(string name, string sha) => throw new InvalidOperationException(name + " was asked for");
        var stock = File.ReadAllBytes(Path.Combine(release, "DATA", "Menu", "ItemShop.gfx"));
        TestAssert.Equal(ItemShopSearch.Stock, Convert.ToHexString(SHA256.HashData(stock)), "the release holds the stock shop movie");
        var folder = Path.Combine(Path.GetTempPath(), "item-shop-search-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "DATA", "Menu")).FullName, "ItemShop.gfx");
        try
        {
            TestAssert.Equal("no DATA\\Menu\\ItemShop.gfx", ItemShopSearch.Apply(folder, NotAsked));
            File.WriteAllBytes(path, stock);
            foreach (var missing in new Func<string, string, byte[]>[] { (_, _) => throw new IOException("no host"), (name, sha) => ServerPart.Checked(name, [1, 2, 3], sha) })
            {
                var refused = false;
                try { ItemShopSearch.Apply(folder, missing); }
                catch (Exception exception) when (exception is IOException or InvalidDataException) { refused = true; }
                TestAssert.True(refused, "no change without the expected tag");
                TestAssert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(stock), "the stock movie stays");
                TestAssert.False(File.Exists(path + ".before-search"), "nothing is written beside it");
            }
            TestAssert.Equal("ItemShop.gfx changed", ItemShopSearch.Apply(folder, Part));
            var changed = File.ReadAllBytes(path);
            TestAssert.True(ItemShopSearch.IsChanged(changed), "the written movie is the expected one");
            TestAssert.True(changed.AsSpan(0, 4).SequenceEqual(stock.AsSpan(0, 4)), "a compressed Scaleform movie of the same version");
            TestAssert.True(File.ReadAllBytes(path + ".before-search").AsSpan().SequenceEqual(stock), "the stock file is kept");
            TestAssert.False(File.Exists(path + ".search"), "no temporary file stays");
            TestAssert.Equal("ItemShop.gfx ready", ItemShopSearch.Apply(folder, NotAsked), "a second run changes nothing");
            TestAssert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(changed), "the changed movie is the same after a second run");
            var other = (byte[])stock.Clone();
            other[^1] ^= 0xFF;
            File.WriteAllBytes(path, other);
            TestAssert.Equal("ItemShop.gfx left as it is (not the stock file)", ItemShopSearch.Apply(folder, NotAsked));
            TestAssert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(other), "another file is untouched");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Check("air.p150-shop-keyboard-only-on-riot-bytes")]
    public static void OnlyOnRiotBytes()
    {
        var memory = GameShopKeyboard.Pointers.ToDictionary(pointer => pointer.Address, pointer => BitConverter.GetBytes(pointer.Stock));
        memory[GameShopKeyboard.CodeAddress] = new byte[GameShopKeyboard.Code.Length];
        byte[] Read(uint address, int length) => memory[address][..length];
        TestAssert.True(GameShopKeyboard.FirstUnexpected(Read) is null, "Riot's game is recognised");
        foreach (var (address, bytes) in memory)
        {
            bytes[^1] ^= 0xFF;
            TestAssert.True(GameShopKeyboard.FirstUnexpected(Read) == address, "one other byte is enough to leave the game alone");
            bytes[^1] ^= 0xFF;
        }
        TestAssert.True(GameShopKeyboard.CodeAddress + GameShopKeyboard.Code.Length <= 0xA1B000, "our code stays in the last page of the game's code");
        foreach (var pointer in GameShopKeyboard.Pointers)
            TestAssert.True(GameShopKeyboard.Code[pointer.Entry] == 0xE9, "each address leads to one of our entries, a jump");
        TestAssert.Equal(0x8991F0u, GameShopKeyboard.Pointers[^1].Stock, "the shop's frame is written last");
        // Windows writes only the low byte of the game's characters: movzx eax, byte [edi], never movzx eax, word [edi].
        TestAssert.True(GameShopKeyboard.Code.AsSpan().IndexOf((ReadOnlySpan<byte>)[0x0F, 0xB6, 0x07]) >= 0, "a character is read as one byte");
        TestAssert.True(GameShopKeyboard.Code.AsSpan().IndexOf((ReadOnlySpan<byte>)[0x0F, 0xB7, 0x07]) < 0, "a character is never read as two bytes");
    }
}
