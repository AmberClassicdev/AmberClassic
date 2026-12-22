using System.Collections.Concurrent;
using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// 1.0.0.150 (20 December 2026): the character whose package a spell script of <c>DATA/Spells</c> belongs to, as Riot's 150 server keyed the
/// effects that script makes (FXCreateGroup, BuffAdd2). The key is not the caster's current character but the character that loaded the script
/// first. A hero loads the spells its record names (<c>Data*Spell1..4</c>, <c>Data*ExtraSpell1..16</c>, then the attacks), each spell loads what
/// its stub's <c>PreLoadBuildingBlocks</c> name in order (<c>BBPreloadSpell</c> under the same character, <c>BBPreloadCharacter</c> loads that
/// character's own list there and then), and the hero's <c>CharScript</c> preloads come last; a script already loaded keeps its first loader.
/// Riot's replays (150/151, 81 games) agree with this model on 242 753 of the 244 768 effects keyed to a character that a stub preloads; the
/// rest are shared particles (Meditate_eff, BloodSlash, globalhit_*) drawn by another character's script, and Orianna in one game of three.
/// Examples: Wukong's E preloads MonkeyKingClone, whose record names his R, so every effect of MonkeyKingSpinToWin is keyed MonkeyKingClone
/// while his Q stays MonkeyKing; Shyvana's ShyvanaTransformLeap preloads ShyvanaTransform and through it ShyvanaDragon, which takes only
/// ShyvanaDoubleAttackHitDragon and the dragon's attacks, so her R and the dragon-form W and E stay under Shyvana. Nidalee's Aspect of the Cougar
/// preloads Nidalee_Cougar, whose record names Takedown, Pounce and Swipe: their effects are keyed Nidalee_Cougar (3 600 in the 1.0.0.151 and 152
/// replays), and so are the spider form's under EliseSpider. A preloaded character is keyed with skin 00 whatever the hero's skin: ShyvanaDragon00
/// beside Shyvana03, Nidalee_Cougar00 beside Nidalee03 and 04, EliseSpider00 beside Elise01 (the last two have a folder for that skin).
/// The model reads the 150 stubs (the client's scripts keep their preload tables), those of a character's own Spells folder first (Elise,
/// Nidalee, Ahri, Kha'Zix), then DATA/Spells.
/// </summary>
internal static class ScriptPackages150
{
    private static readonly string[] RecordKeys = BuildRecordKeys();
    private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> ByHero = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, IReadOnlyList<(bool Character, string Name)>> Preloads = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The package key of a script run by <paramref name="caster"/>, or 0 when the model does not place the script (not a stub of DATA/Spells
    /// loaded in the chain of the caster's hero).
    /// </summary>
    internal static uint PackageOf(string scriptName, Entity caster, WorldState world, GameDataPaths paths)
    {
        if (string.IsNullOrEmpty(scriptName)) return 0;
        var hero = caster.UnitType == UnitType.Hero && caster.OwnerNetId == 0 ? caster
            : caster.OwnerNetId != 0 && world.Get(caster.OwnerNetId) is { UnitType: UnitType.Hero } owner ? owner : null;
        if (hero is null || string.IsNullOrEmpty(hero.ChampionName)) return 0;
        if (OriannaPackageOf(scriptName, hero) is not 0 and var measured) return measured;
        var owners = ByHero.GetOrAdd(paths.Root + "|" + hero.ChampionName, _ => Load(paths, hero.ChampionName));
        if (!owners.TryGetValue(scriptName, out var character)) return 0;
        var skin = string.Equals(character, hero.ChampionName, StringComparison.OrdinalIgnoreCase) ? hero.SkinId : 0;
        return Amberline.Network.Protocol.Patch150Wire.CharacterPackageHash(character, skin);
    }

    /// <summary>
    /// Orianna's scripts, which the model does not place: the keys of the six games of the 1.0.0.150 to 152 replays (skins 0, 0, 0, 1, 2 and 3, no
    /// exception in 5 033 effects and 4 699 buffs). With the base skin the ball's scripts are keyed OriannaBall and Dissonance OriannaNoBall; with
    /// any other skin both are keyed Orianna, skin 00. Protect's hit, Shockwave and its stun are OriannaNoBall in all six. 0 for another script.
    /// </summary>
    internal static uint OriannaPackageOf(string scriptName, Entity hero)
    {
        if (!string.Equals(hero.ChampionName, "Orianna", StringComparison.OrdinalIgnoreCase)) return 0;
        var character = scriptName.ToLowerInvariant() switch
        {
            "orianaghost" or "orianaghostminion" or "orianaghostself" or "orianaredact" => hero.SkinId == 0 ? "OriannaBall" : "Orianna",
            "orianadissonancecommand" or "orianahaste" or "orianaslow" or "orianaredactshield" => hero.SkinId == 0 ? "OriannaNoBall" : "Orianna",
            "orianaspellsword" or "orianapowerdaggerdisplay" => "Orianna",
            "orianaredactdamage" or "orianadetonatecommand" or "orianastun" => "OriannaNoBall",
            _ => null,
        };
        return character is null ? 0 : Amberline.Network.Protocol.Patch150Wire.CharacterPackageHash(character, 0);
    }

    /// <summary>The first loader of every script in <paramref name="hero"/>'s chain (script name to character folder name).</summary>
    internal static IReadOnlyDictionary<string, string> Load(GameDataPaths paths, string hero)
    {
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void LoadSpell(string name, string package)
        {
            if (!owners.TryAdd(name, package)) return;
            foreach (var (isCharacter, target) in PreloadsOf(paths, SpellStub(paths, name, package, hero)))
                if (isCharacter) LoadCharacter(target);
                else LoadSpell(target, package);
        }

        void LoadCharacter(string name)
        {
            if (!loaded.Add(name)) return;
            var folder = CharacterFolder(paths, name);
            if (folder is null) return;
            foreach (var spell in RecordSpells(paths, folder)) LoadSpell(spell, folder);
            foreach (var (isCharacter, target) in PreloadsOf(paths, Path.Combine("DATA", "Characters", folder, "Scripts", "CharScript" + folder + ".luaobj")))
                if (isCharacter) LoadCharacter(target);
                else LoadSpell(target, folder);
        }

        LoadCharacter(hero);
        return owners;
    }

    private static string SpellStub(GameDataPaths paths, string name, string package, string hero)
    {
        foreach (var character in new[] { package, hero })
        {
            var own = Path.Combine("DATA", "Characters", character, "Spells", name + ".luaobj");
            if (File.Exists(CaseInsensitivePaths.Resolve(Path.Combine(paths.Root, own)))) return own;
        }
        return Path.Combine("DATA", "Spells", name + ".luaobj");
    }

    private static string? CharacterFolder(GameDataPaths paths, string name)
    {
        var directory = CaseInsensitivePaths.Resolve(Path.Combine(paths.Root, "DATA", "Characters", name));
        return Directory.Exists(directory) && File.Exists(CaseInsensitivePaths.Resolve(Path.Combine(directory, Path.GetFileName(directory) + ".inibin")))
            ? Path.GetFileName(directory) : null;
    }

    private static IEnumerable<string> RecordSpells(GameDataPaths paths, string folder)
    {
        InibinData record;
        try { record = InibinReader.Load(CaseInsensitivePaths.Resolve(Path.Combine(paths.Root, "DATA", "Characters", folder, folder + ".inibin"))); }
        catch (Exception exception) when (exception is InibinException or IOException) { yield break; }
        foreach (var key in RecordKeys)
            if (record.TryGetValue(InibinReader.KeyHash(key), out var value) && value.Kind == InibinValueKind.String && value.AsString() is { Length: > 0 } spell)
                yield return spell;
    }

    private static IReadOnlyList<(bool Character, string Name)> PreloadsOf(GameDataPaths paths, string relative) =>
        Preloads.GetOrAdd(paths.Root + "|" + relative, _ =>
        {
            var path = CaseInsensitivePaths.Resolve(Path.Combine(paths.Root, relative));
            if (!File.Exists(path)) return Array.Empty<(bool, string)>();
            var script = BbScriptLoader.Build(Path.GetFileNameWithoutExtension(path), path, LuaObjectReader.Load(path)).Script;
            if (script is null) return Array.Empty<(bool, string)>();
            var list = new List<(bool, string)>();
            foreach (var block in script.PreLoad)
                if (block.Param("Name") is BbValue.Text { Value: { Length: > 0 } name })
                {
                    if (block.Function == "BBPreloadSpell") list.Add((false, name));
                    else if (block.Function == "BBPreloadCharacter") list.Add((true, name));
                }
            return list;
        });

    private static string[] BuildRecordKeys()
    {
        var keys = new List<string>();
        for (var i = 1; i <= 4; i++) keys.Add($"Data*Spell{i}");
        for (var i = 1; i <= 16; i++) keys.Add($"Data*ExtraSpell{i}");
        keys.Add("Data*BaseAttack");
        for (var i = 1; i <= 8; i++) keys.Add($"Data*ExtraAttack{i}");
        keys.Add("Data*CritAttack");
        for (var i = 1; i <= 8; i++) keys.Add($"Data*ExtraCritAttack{i}");
        return keys.ToArray();
    }
}
