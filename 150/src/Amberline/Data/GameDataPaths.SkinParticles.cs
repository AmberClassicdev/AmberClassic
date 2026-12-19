namespace Amberline.Data;

/// <summary>
/// NOT RETAIL, port 150: the particles of the 1.0.0.150 skin folders. Release 0.0.0.133 keeps the particles of a few champions
/// (Ahri, Elise and her spiders, Kha'Zix, Nidalee) in <c>Characters/&lt;name&gt;/Skins/&lt;skin&gt;/Particles</c>, and its
/// <c>Particles/troy.filelist</c> does not list them. The server sends an effect only when the client has its particle
/// (<see cref="GameData.HasClientParticle"/>), so every scripted effect of those champions was dropped. <see cref="Data"/> answers
/// <c>Particles/troy.filelist</c> with the release's list plus the names in those folders (a cached file; the release's own is not changed).
/// </summary>
public sealed partial class GameDataPaths
{
    private string? _particleList;
    private Dictionary<uint, (string Character, int Skin)[]>? _skinParticleOwners;

    /// <summary>
    /// The particles of the skin folders by the hash the wire carries for an effect name (<see cref="GameData.ParticleStem"/>): the
    /// characters whose <c>Skins/&lt;skin&gt;/Particles</c> folder holds the file, each with the folder's skin number (-1 for
    /// <c>Base</c>). The 1.0.0.150 client finds such a file only through that character's resource package, which the 150
    /// FXCreateGroup names (Patch150Wire.FxCreateGroup).
    /// </summary>
    public IReadOnlyDictionary<uint, (string Character, int Skin)[]> SkinParticleOwners()
    {
        if (_skinParticleOwners is not null) return _skinParticleOwners;
        var owners = new Dictionary<uint, List<(string, int)>>();
        var characters = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", "Characters"));
        if (Directory.Exists(characters))
            foreach (var character in Directory.EnumerateDirectories(characters).Order(StringComparer.OrdinalIgnoreCase))
            {
                var skins = CaseInsensitivePaths.Resolve(Path.Combine(character, "Skins"));
                if (!Directory.Exists(skins)) continue;
                foreach (var skin in Directory.EnumerateDirectories(skins).Order(StringComparer.OrdinalIgnoreCase))
                {
                    var folder = Path.GetFileName(skin);
                    int number;
                    if (folder.Equals("Base", StringComparison.OrdinalIgnoreCase)) number = -1;
                    else if (!folder.StartsWith("Skin", StringComparison.OrdinalIgnoreCase) ||
                             !int.TryParse(folder.AsSpan(4), System.Globalization.NumberStyles.None,
                                 System.Globalization.CultureInfo.InvariantCulture, out number)) continue;
                    var particles = CaseInsensitivePaths.Resolve(Path.Combine(skin, "Particles"));
                    if (!Directory.Exists(particles)) continue;
                    foreach (var file in Directory.EnumerateFiles(particles).Order(StringComparer.OrdinalIgnoreCase))
                    {
                        var name = Path.GetFileName(file);
                        if (!name.EndsWith(".troybin", StringComparison.OrdinalIgnoreCase) &&
                            !name.EndsWith(".troy", StringComparison.OrdinalIgnoreCase)) continue;
                        var hash = Amberline.Network.Protocol.SpellPackets.BuffNameHash(GameData.ParticleStem(name));
                        if (!owners.TryGetValue(hash, out var list)) owners[hash] = list = new();
                        var entry = (Path.GetFileName(character), number);
                        if (!list.Contains(entry)) list.Add(entry);
                    }
                }
            }
        return _skinParticleOwners = owners.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
    }

    private Dictionary<uint, uint>? _particleNameHashes150;

    /// <summary>
    /// The 1.0.0.150 client's effect-name hash by the 132 one. The 132 client keys its <c>EffectHashMap</c> by the hash of each listed
    /// name cut at its dot (0x4eb6e0: <c>abc.troy</c> gives <c>abc</c>). The 150 client (0x4b6e90) only takes a trailing <c>bin</c> off
    /// the listed name and hashes the rest whole (0x7f41a0, the same lower-case hash), so its key is the hash of <c>abc.troy</c>; a hash
    /// outside its map logs "EffectHashMap::HashToName - Match not found" and the effect is made under the name <c>0x%08lx</c> (0x9a0960),
    /// which no package holds. The names are those of <c>Particles/troy.filelist</c> with the skin folders' (<see cref="Data"/>).
    /// </summary>
    public IReadOnlyDictionary<uint, uint> ParticleNameHashes150()
    {
        if (_particleNameHashes150 is not null) return _particleNameHashes150;
        var hashes = new Dictionary<uint, uint>();
        var list = Data("Particles/troy.filelist");
        if (File.Exists(list))
            foreach (var entry in System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(list)).Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
                var listed = entry.EndsWith("bin", StringComparison.OrdinalIgnoreCase) ? entry[..^"bin".Length] : entry;
                hashes.TryAdd(Amberline.Network.Protocol.SpellPackets.BuffNameHash(GameData.ParticleStem(entry)),
                    Amberline.Network.Protocol.SpellPackets.BuffNameHash(listed));
            }
        return _particleNameHashes150 = hashes;
    }

    private string? ParticleListWithSkins(string listed)
    {
        if (_particleList is not null) return _particleList;
        var characters = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", "Characters"));
        if (!Directory.Exists(characters)) return null;
        var extra = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var character in Directory.EnumerateDirectories(characters))
        {
            var skins = CaseInsensitivePaths.Resolve(Path.Combine(character, "Skins"));
            if (!Directory.Exists(skins)) continue;
            foreach (var skin in Directory.EnumerateDirectories(skins))
            {
                var particles = CaseInsensitivePaths.Resolve(Path.Combine(skin, "Particles"));
                if (!Directory.Exists(particles)) continue;
                foreach (var file in Directory.EnumerateFiles(particles))
                {
                    var name = Path.GetFileName(file);
                    if (name.EndsWith(".troybin", StringComparison.OrdinalIgnoreCase)) extra.Add(name[..^"bin".Length]);
                    else if (name.EndsWith(".troy", StringComparison.OrdinalIgnoreCase)) extra.Add(name);
                }
            }
        }
        if (extra.Count == 0) return null;
        var original = File.ReadAllBytes(listed);
        var text = System.Text.Encoding.Latin1.GetString(original).TrimEnd('\0') + "\0" + string.Join("\0", extra) + "\0";
        var key = $"{listed}|{original.Length}|{string.Join("|", extra)}";
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)))[..16].ToLowerInvariant();
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "amberline-150-data", "particles-" + hash)).FullName;
        var target = Path.Combine(folder, "troy.filelist");
        if (!File.Exists(target))
        {
            var temporary = target + "." + Environment.ProcessId + "-" + Guid.NewGuid().ToString("N")[..8];
            File.WriteAllBytes(temporary, System.Text.Encoding.Latin1.GetBytes(text));
            try { File.Move(temporary, target); }
            catch (IOException) when (File.Exists(target)) { File.Delete(temporary); }
        }
        return _particleList = target;
    }
}
