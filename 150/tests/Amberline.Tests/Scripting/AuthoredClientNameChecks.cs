using System.Text.RegularExpressions;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL: every name a script written for 1.0.0.150 (150/scripts) sends to the client must be a name the 1.0.0.150 client's own
/// files hold. A name of another version (a 4.17 particle, a buff the client has no script for) reaches the client as a hash it cannot
/// resolve: the effect is not drawn, the buff has no icon or tooltip, the clip does not play.
/// </summary>
public static class AuthoredClientNameChecks
{
    private static readonly string[] Effects = ["EffectName", "EffectNameForOtherTeam"];

    /// <summary>The client's own DATA folder (not the server scripts placed under projects/).</summary>
    private static string ClientData() =>
        Path.Combine(Environment.GetEnvironmentVariable("GAME_DATA_ROOT") ?? throw new InvalidOperationException("GAME_DATA_ROOT is not set"), "DATA");

    private static HashSet<string> Stems(string data, string pattern) =>
        Directory.EnumerateFiles(data, pattern, SearchOption.AllDirectories).Select(f => Path.GetFileNameWithoutExtension(f)!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The ASCII words of a character's .blnd files: its clip names are among them (two letters and up: ZyraThornPlant's Up).</summary>
    private static HashSet<string> Clips(string characterFolder)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // A character kept one folder per skin (Khazix, Elise ...) has its .blnd under Skins/<skin>.
        foreach (var file in Directory.EnumerateFiles(characterFolder, "*.blnd", SearchOption.AllDirectories))
            foreach (Match word in Regex.Matches(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(file)), "[A-Za-z0-9_]{2,}"))
                names.Add(word.Value);
        return names;
    }

    /// <summary>
    /// The problems of the written scripts whose file name starts with one of <paramref name="prefixes"/> (all scripts when empty):
    /// effects that are no particle of the client, buffs that are no script of the client, clips no character of that name has, minion
    /// skins that are no character of the client.
    /// </summary>
    public static List<string> Problems(params string[] prefixes)
    {
        var data = ClientData();
        var particles = Stems(data, "*.troybin");
        // The client's own index of its particles names some whose .troybin a partial copy of the game lacks.
        var index = Path.Combine(data, "Particles", "troy.filelist");
        if (File.Exists(index))
            foreach (var entry in File.ReadAllText(index).Split(new[] { (char)0, (char)10, (char)13 }, StringSplitOptions.RemoveEmptyEntries))
                particles.Add(Path.GetFileNameWithoutExtension(entry));
        var scripts = Stems(data, "*.luaobj");
        var characters = Directory.EnumerateDirectories(Path.Combine(data, "Characters")).Select(d => Path.GetFileName(d)!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var clips = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> ClipsOf(string character) =>
            clips.TryGetValue(character, out var known) ? known : clips[character] = Clips(Path.Combine(data, "Characters", character));

        var problems = new List<string>();
        var root = GameDataPaths.AuthoredRoot ?? throw new InvalidOperationException("no written scripts");
        foreach (var file in Directory.EnumerateFiles(root, "*.lua", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (Path.GetFileName(Path.GetDirectoryName(file)) == "Patches") continue;
            var subject = name.StartsWith("CharScript", StringComparison.Ordinal) ? name["CharScript".Length..] : name;
            if (prefixes.Length != 0 && !prefixes.Any(p => subject.StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;
            var loaded = LuaTableSource.Load(File.ReadAllText(file), file);
            if (loaded.Status != LuaLoadStatus.Success) continue;
            var built = BbScriptLoader.Build(name, file, loaded.Globals);
            if (built.Script is null) continue;
            // The characters a clip of this script may belong to: those whose name starts the script's name (SyndraQSpell: Syndra,
            // and SyndraSphere would be asked by its own name).
            // A champion's own units count too (ZyraSeed and ZyraThornPlant for Zyra's scripts: the passive's seed and plant play their clips).
            var heads = characters.Where(c => subject.StartsWith(c, StringComparison.OrdinalIgnoreCase)).ToArray();
            var owners = characters.Where(c => heads.Any(h => c.StartsWith(h, StringComparison.OrdinalIgnoreCase))).ToArray();
            foreach (var (hook, block) in built.Script.Walk())
            {
                foreach (var key in Effects)
                    if (block.Text(key) is { Length: > 0 } effect && !particles.Contains(Path.GetFileNameWithoutExtension(effect.Trim())))
                        problems.Add($"{name} {hook}: effect {effect} is no particle of the 1.0.0.150 client");
                // A buff added with IsHiddenOnClient = true is never sent, so its name is the server's own.
                if (block.Function is "BBSpellBuffAdd" && block.Param("IsHiddenOnClient") is not BbValue.Bool { Value: true } &&
                    block.Text("BuffName") is { Length: > 0 } buff && !scripts.Contains(buff))
                    problems.Add($"{name} {hook}: buff {buff} is no script of the 1.0.0.150 client");
                if (block.Function is "BBSpawnMinion" or "BBSpawnPet" && block.Text("Skin") is { Length: > 0 } skin && !characters.Contains(skin))
                    problems.Add($"{name} {hook}: {skin} is no character of the 1.0.0.150 client");
                var wanted = block.Function switch
                {
                    "BBPlayAnimation" => new[] { block.Text("AnimationName") },
                    "BBOverrideAnimation" => new[] { block.Text("ToOverrideAnim"), block.Text("OverrideAnim") },
                    _ => [],
                };
                foreach (var clip in wanted)
                    // NONE is no clip: an override to it stops the overridden clip (Kha'Zix's Hide_Claws, as Riot's 4.17 server sent it).
                    if (clip is { Length: > 0 } && clip != "NONE" && owners.Length != 0 && !owners.Any(owner => ClipsOf(owner).Contains(clip)))
                        problems.Add($"{name} {hook}: clip {clip} is in no .blnd of {string.Join(", ", owners)}");
            }
        }
        return problems;
    }

    [Check("scripting.authored150-names-exist-in-the-client")]
    public static void EveryNameSentIsAClientName()
    {
        var problems = Problems();
        TestAssert.Equal(Array.Empty<string>(), problems.ToArray(), string.Join(Environment.NewLine, problems));
    }

    // The five champions reviewed together (19 Dec 2026); the check above covers every script.
    [Check("scripting.authored150-names-exist-in-the-client-rengar-syndra-varus-ziggs-zyra")]
    public static void TheReviewedChampionsSendClientNames()
    {
        var problems = Problems("Rengar", "Syndra", "Varus", "Ziggs", "Zyra");
        TestAssert.Equal(Array.Empty<string>(), problems.ToArray(), string.Join(Environment.NewLine, problems));
    }
}
