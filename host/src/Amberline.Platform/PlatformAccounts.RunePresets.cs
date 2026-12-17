using System.Text.Json;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 17 December 2026): ready-made rune pages in every player's rune book. The first time an
/// account is read after this build, each preset the account can equip (it owns the runes and has the level for tier 3) goes on one of
/// its empty, untouched pages ("Page N", not the current page), named "Preset AD" and so on; pages the player filled are never touched and
/// no page is added. It happens once per account (rune-presets.json beside accounts.json lists the accounts done), so a player who renames,
/// empties or refills a preset page keeps it that way.
/// </summary>
public sealed partial class PlatformAccounts
{
    /// <summary>The presets: name, then 9 marks, 9 seals, 9 glyphs and 3 quintessences (1.0.0.132's Greater runes, the bots' pages).</summary>
    internal static readonly (string Name, int Red, int Yellow, int Blue, int Black)[] RunePresets =
    [
        // 5245 +0.95 AD, 5273 +0.95 magic pen (marks); 5317 +1.41 armor, 5331 +0.41 mana regen (seals); 5289 +1.49 MR, 5290 +0.15 MR/level,
        // 5298 +0.17 AP/level (glyphs); 5335 +2.25 AD, 5337 +3.4% attack speed, 5345 +26 health, 5357 +4.95 AP (quintessences).
        ("Preset AD", 5245, 5317, 5290, 5335),
        ("Preset AP", 5273, 5317, 5298, 5357),
        ("Preset Tank", 5245, 5317, 5290, 5345),
        ("Preset Jungle", 5245, 5317, 5290, 5337),
        ("Preset Support", 5273, 5331, 5289, 5357),
    ];

    private string _presetsPath = "";
    private HashSet<long> _presetsSeeded = [];

    internal static Dictionary<int, int> PresetSlots((string Name, int Red, int Yellow, int Blue, int Black) preset)
    {
        var slots = new Dictionary<int, int>();
        for (var i = 0; i < 9; i++)
        {
            slots[1 + i] = preset.Red;
            slots[10 + i] = preset.Yellow;
            slots[19 + i] = preset.Blue;
        }
        for (var i = 0; i < 3; i++) slots[28 + i] = preset.Black;
        return slots;
    }

    private static HashSet<long> ReadPresetsSeeded(string path)
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<HashSet<long>>(File.ReadAllText(path)) ?? [] : []; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return []; }
    }

    /// <summary>Under the gate: the account with its presets placed, saved (once per account).</summary>
    private PlatformAccount? WithRunePresets(PlatformAccount? account)
    {
        if (account is null || _presetsPath.Length == 0 || _presetsSeeded.Contains(account.Id)) return account;
        var pages = RunePagesFor(account).ToList();
        var changed = false;
        foreach (var preset in RunePresets)
        {
            if (pages.Any(page => page.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase))) continue;
            var target = pages.FindIndex(page => !page.IsCurrent && page.Slots.Count == 0 &&
                System.Text.RegularExpressions.Regex.IsMatch(page.Name, @"^Page \d+$"));
            if (target < 0) break;
            var slots = PresetSlots(preset);
            try { ValidateSlots(account, slots, equipping: true); }
            catch (ArgumentException) { continue; }
            pages[target] = pages[target] with { Name = preset.Name, Slots = slots };
            changed = true;
        }
        var placed = account;
        if (changed)
        {
            placed = account with { RunePages = pages.OrderBy(page => page.PageId).ToArray() };
            try { Save(_state with { Accounts = _state.Accounts.Select(a => a.Id == account.Id ? placed : a).ToArray() }); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return account; }
        }
        _presetsSeeded.Add(account.Id);
        try
        {
            File.WriteAllText(_presetsPath + ".tmp", JsonSerializer.Serialize(_presetsSeeded.Order().ToArray()));
            File.Move(_presetsPath + ".tmp", _presetsPath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return placed;
    }
}
