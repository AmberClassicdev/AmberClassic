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
