namespace Amberline.Data;

/// <summary>
/// NOT RETAIL, port 150: the names the 1.0.0.150 client can turn back from a hash, by the lists it reads them from. Release 0.0.0.133
/// keeps the spells and buffs of a few champions (Ahri, Elise and her spiders, Kha'Zix, Nidalee and Nidalee_Cougar) in
/// <c>Characters/&lt;name&gt;/Spells</c> only, and the client reads those folders for some maps and not for others:
/// <list type="bullet">
/// <item>The spell map that SetSpellData, Spellbook::AvatarInit and the event system unhash through (0x90bea0, filled by 0x90b7b0): the
/// names of <c>Data/Spells/ini.filelist</c> cut at their first dot, hashed with 0x7f41a0. The character folders' <c>Spells/*.ini</c> are
/// read only when that list is missing, and the release ships it, so a character-folder spell is not in the map ("PKT_S2C_SetSpellData
/// cannot unhash spell name!"). The 132 client (0x8208c0) read <c>Data/Spells</c> only, where 1.0.0.132 kept every spell.</item>
/// <item>The buff map (BuffHashMap, 0x4526b0): <c>Data/Spells/*.lua</c> and each <c>Data/Characters/*/Spells/*.lua</c>, through the
/// folders' <c>lua.filelist</c>. The 132 one (0x42b8e3) read <c>Data/Spells</c> and <c>Data/Items</c>. A buff of a character folder is
/// named here, but the 150 BuffAdd2 loads its script from the resource package it names (0x4b5863: 0x949d50 picks the package by the key at
/// 13, an unknown key or 0 gives the shared package, which lists <c>Data/Spells</c>; 0x90b6a0 then loads the script there). A character's
/// package lists its <c>/Spells</c> and <c>/Buffs</c> folders (0x769ff0), so such a buff needs that character's key, else the client
/// asserts "script" (BuffManager_Client.cpp line 128) and shows nothing.</item>
/// </list>
/// </summary>
public sealed partial class GameDataPaths
{
    private HashSet<uint>? _clientSpellListHashes;
    private Dictionary<uint, string>? _characterFolderSpells;
    private Dictionary<uint, string[]>? _characterFolderBuffOwners;

    /// <summary>The 1.0.0.150 client's spell map keys: each name of the release's own <c>DATA/Spells/ini.filelist</c> cut at its first dot.</summary>
    public IReadOnlySet<uint> ClientSpellListHashes()
    {
        if (_clientSpellListHashes is not null) return _clientSpellListHashes;
        var hashes = new HashSet<uint>();
        foreach (var name in ListedNames(Path.Combine(Root, "DATA", "Spells"), "ini.filelist"))
            hashes.Add(Amberline.Network.Protocol.SpellPackets.BuffNameHash(name));
        return _clientSpellListHashes = hashes;
    }

    /// <summary>
    /// The spells the release keeps only in a character's <c>Spells</c> folder (a record, <c>.inibin</c>, there and no name of
    /// <see cref="ClientSpellListHashes"/>), by their hash: the names the 150 client cannot unhash.
    /// </summary>
    public IReadOnlyDictionary<uint, string> CharacterFolderSpells()
    {
        if (_characterFolderSpells is not null) return _characterFolderSpells;
        var listed = ClientSpellListHashes();
        var spells = new Dictionary<uint, string>();
        foreach (var folder in CharacterSpellFolders())
            foreach (var file in Directory.EnumerateFiles(folder, "*.inibin").Order(StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var hash = Amberline.Network.Protocol.SpellPackets.BuffNameHash(name);
                if (!listed.Contains(hash)) spells.TryAdd(hash, name);
            }
        return _characterFolderSpells = spells;
    }

    /// <summary>
    /// The buffs the release keeps only in a character's <c>Spells</c> folder (a name of its <c>lua.filelist</c> or a record there, and
    /// none of <c>Data/Spells</c>' <c>lua.filelist</c> or <c>ini.filelist</c>), by their hash: the characters whose folder holds each.
    /// </summary>
    public IReadOnlyDictionary<uint, string[]> CharacterFolderBuffOwners()
    {
        if (_characterFolderBuffOwners is not null) return _characterFolderBuffOwners;
        var shared = new HashSet<uint>(ClientSpellListHashes());
        foreach (var name in ListedNames(Path.Combine(Root, "DATA", "Spells"), "lua.filelist"))
            shared.Add(Amberline.Network.Protocol.SpellPackets.BuffNameHash(name));
        var owners = new Dictionary<uint, List<string>>();
        foreach (var folder in CharacterSpellFolders())
        {
            var character = Path.GetFileName(Path.GetDirectoryName(folder)!);
            var names = ListedNames(folder, "lua.filelist")
                .Concat(Directory.EnumerateFiles(folder, "*.inibin").Select(Path.GetFileNameWithoutExtension).OfType<string>());
            foreach (var name in names)
            {
                var hash = Amberline.Network.Protocol.SpellPackets.BuffNameHash(name);
                if (shared.Contains(hash)) continue;
                if (!owners.TryGetValue(hash, out var list)) owners[hash] = list = new();
                if (!list.Contains(character, StringComparer.OrdinalIgnoreCase)) list.Add(character);
            }
        }
        return _characterFolderBuffOwners = owners.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
    }

    // The names of a NUL-separated list in a folder of the release, each cut at its first dot (0x90b7b0 and 0x452980 both cut there).
    private static IEnumerable<string> ListedNames(string folder, string list)
    {
        var path = CaseInsensitivePaths.Resolve(Path.Combine(folder, list));
        if (!File.Exists(path)) yield break;
        foreach (var entry in System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(path)).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var dot = entry.IndexOf('.');
            var name = dot < 0 ? entry : entry[..dot];
            if (name.Length > 0) yield return name;
        }
    }
}
