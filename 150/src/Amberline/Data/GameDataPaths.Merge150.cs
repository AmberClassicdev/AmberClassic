using System.Security.Cryptography;
using System.Text;
using Amberline.Core;

namespace Amberline.Data;

/// <summary>
/// Port 1.0.0.150: the three folders the server enumerates and reads spells, items and talents from (<c>DATA/Spells</c>, <c>DATA/Items</c>,
/// <c>DATA/Talents</c>), merged once into a cache folder, because the 1.0.0.150 release (live 0.0.0.133) differs from 132 in two ways:
/// <list type="bullet">
/// <item>its gameplay scripts carry no code (see <see cref="GameDataPaths.ScriptsRoot"/>): the merged folder takes every <c>.luaobj</c> the
/// 1.0.0.132 folder has in the same place, and keeps the 150 file for the names 132 never had;</item>
/// <item>seven characters keep their spell files in <c>DATA/Characters/&lt;name&gt;/Spells</c> instead of <c>DATA/Spells</c> (Ahri, Elise,
/// EliseSpider, EliseSpiderling, Khazix, Nidalee, Nidalee_Cougar: Nidalee's JavelinToss.inibin is only there). The merged Spells folder adds
/// them, a name already in <c>DATA/Spells</c> winning.</item>
/// </list>
/// The server reads these folders by name and by listing (GameData's spell names, the script resolver's index, the item and summoner modules), so a
/// merged folder serves both without a change to the readers. The cache is <c>%TEMP%/amberline-150-data/&lt;key&gt;</c>, the key a hash of the two
/// roots and their listings; it is built once into a temporary folder and moved into place, so parallel processes share it. Only the files of
/// the three folders are copied (no subfolder: <c>Spells/Icons2D</c> holds images the server never reads), a few thousand small files.
/// </summary>
public sealed partial class GameDataPaths
{
    private static readonly string[] MergedFolders = ["Spells", "Items", "Talents"];

    // One merged folder per pair of roots and process: every GameDataPaths of a match (GameData.Default, ForMap) shares it.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<string?>> MergedByRoots = new(StringComparer.Ordinal);

    private string? _merged;
    private bool _mergedChecked;

    /// <summary>The merged DATA folder (holding Spells, Items and Talents), or null when the release needs none (a 132 or 126 folder).</summary>
    public string? MergedData
    {
        get
        {
            if (_mergedChecked) return _merged;
            _merged = MergedByRoots.GetOrAdd(Root + "|" + ScriptsRoot, _ => new Lazy<string?>(BuildMerged)).Value;
            _mergedChecked = true;
            return _merged;
        }
    }

    private string? MergedPath(string relativePath)
    {
        var parts = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 1 or > 2 || !MergedFolders.Contains(parts[0], StringComparer.OrdinalIgnoreCase)) return null;
        if (MergedData is not { } merged) return null;
        var folder = MergedFolders.First(name => name.Equals(parts[0], StringComparison.OrdinalIgnoreCase));
        return parts.Length == 1 ? Path.Combine(merged, folder) : CaseInsensitivePaths.Resolve(Path.Combine(merged, folder, parts[1]));
    }

    private IEnumerable<string> CharacterSpellFolders()
    {
        var characters = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", "Characters"));
        if (!Directory.Exists(characters)) yield break;
        foreach (var character in Directory.EnumerateDirectories(characters).OrderBy(path => path, StringComparer.Ordinal))
            foreach (var sub in Directory.EnumerateDirectories(character))
                if (Path.GetFileName(sub).Equals("Spells", StringComparison.OrdinalIgnoreCase)) yield return sub;
    }

    private string? BuildMerged()
    {
        var characterSpells = CharacterSpellFolders().ToArray();
        var authored = AuthoredSpells().ToArray();
        var authoredItems = AuthoredScripts("Items").ToArray();
        if (ScriptsRoot is null && characterSpells.Length == 0 && authored.Length == 0 && authoredItems.Length == 0) return null;
        // The plan: target folder -> file name -> source path, later sources winning only where the rule says so.
        var plan = MergedFolders.ToDictionary(folder => folder, _ => new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            StringComparer.Ordinal);
        foreach (var folder in MergedFolders)
        {
            var own = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", folder));
            if (Directory.Exists(own))
                foreach (var file in Directory.EnumerateFiles(own)) plan[folder][Path.GetFileName(file)] = file;
        }
        foreach (var folder in characterSpells)
            foreach (var file in Directory.EnumerateFiles(folder)) plan["Spells"].TryAdd(Path.GetFileName(file), file);
        // The release's own spell scripts (its stubs), before the 132 scripts replace them: a written script keeps the stub's globals.
        var stubs = new Dictionary<string, string>(plan["Spells"], StringComparer.OrdinalIgnoreCase);
        var itemStubs = new Dictionary<string, string>(plan["Items"], StringComparer.OrdinalIgnoreCase);
        var talentStubs = new Dictionary<string, string>(plan["Talents"], StringComparer.OrdinalIgnoreCase);
        if (ScriptsRoot is not null)
            foreach (var folder in MergedFolders)
            {
                var scripts = CaseInsensitivePaths.Resolve(Path.Combine(ScriptsRoot, "DATA", folder));
                if (Directory.Exists(scripts))
                    foreach (var file in Directory.EnumerateFiles(scripts, "*.luaobj")) plan[folder][Path.GetFileName(file)] = file;
            }
        // NOT RETAIL: the scripts written for Amberline win over every shipped file of their name (GameDataPaths.Authored.cs).
        foreach (var (name, source) in authored) plan["Spells"][name] = source;
        foreach (var (name, source) in authoredItems) plan["Items"][name] = source;
        var composed = authored.ToDictionary(item => item.Name, item => item.Source, StringComparer.OrdinalIgnoreCase);
        var serverTorches = new Dictionary<string, List<(string Slot, string Effect, string? Bone)>>(StringComparer.OrdinalIgnoreCase);
        var composedItems = authoredItems.ToDictionary(item => item.Name, item => item.Source, StringComparer.OrdinalIgnoreCase);
        if (ScriptsRoot is not null)
        {
            KeepCastTypeOfTheScript(plan["Spells"], composed);
            KeepDefaultEffectsOfTheScript(plan["Spells"], composed, stubs);
            serverTorches = ServerTorchesOfTheScript(plan["Spells"], composed, stubs);
        }

        var key = new StringBuilder();
        foreach (var (folder, files) in plan)
            foreach (var (name, source) in files)
                key.Append(folder).Append('/').Append(name).Append('|').Append(source).Append('|').Append(new FileInfo(source).Length).Append('|')
                    .Append(File.GetLastWriteTimeUtc(source).Ticks).Append('\n');
        // NOT RETAIL: the patches of shipped scripts (GameDataPaths.Patches.cs) are part of the plan.
        foreach (var patch in PatchFiles())
            key.Append("Patches/").Append(Path.GetFileName(patch)).Append('|').Append(new FileInfo(patch).Length).Append('|')
                .Append(File.GetLastWriteTimeUtc(patch).Ticks).Append('\n');
        // The buff torches the server draws (ServerTorchesOfTheScript) are part of the plan too.
        foreach (var (name, torches) in serverTorches)
            key.Append("ServerTorch/").Append(name).Append('|').Append(string.Join(",", torches.Select(torch => $"{torch.Slot}={torch.Effect}@{torch.Bone}"))).Append('\n');
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key.ToString())))[..16].ToLowerInvariant();
        var cache = Path.Combine(Path.GetTempPath(), "amberline-150-data");
        var target = Path.Combine(cache, hash);
        if (File.Exists(Path.Combine(target, Stamp))) return target;

        var building = Path.Combine(cache, hash + ".building-" + Environment.ProcessId + "-" + Guid.NewGuid().ToString("N")[..8]);
        foreach (var (folder, files) in plan)
        {
            var into = Directory.CreateDirectory(Path.Combine(building, folder)).FullName;
            foreach (var (name, source) in files)
                if (folder == "Spells" && composed.ContainsKey(name))
                    File.WriteAllText(Path.Combine(into, name), ComposeAuthored(stubs.GetValueOrDefault(name), source));
                else if (folder == "Items" && composedItems.ContainsKey(name))
                    File.WriteAllText(Path.Combine(into, name), ComposeAuthored(itemStubs.GetValueOrDefault(name), source));
                // A patch edits the 1.0.0.132 script; the release's own stub (no 1.0.0.132 folder, or none with this script) is copied as it is.
                // Talents/<id> takes a patch too (Patches/231.lua, Deadliness): mastery ids (100 to 463) and item ids (1001 and up) do not overlap.
                else if (folder is "Spells" or "Items" or "Talents" && PatchFor(name) is { } patch && !IsStub(folder, name, source))
                    File.WriteAllText(Path.Combine(into, name), ComposePatched(source, patch));
                else File.Copy(source, Path.Combine(into, name));
            if (folder == "Spells")
                foreach (var (name, torches) in serverTorches)
                    WithServerTorches(Path.Combine(into, name), torches);
        }
        File.WriteAllText(Path.Combine(building, Stamp), key.ToString());

        bool IsStub(string folder, string name, string source) =>
            (folder == "Spells" ? stubs : folder == "Items" ? itemStubs : talentStubs).TryGetValue(name, out var stub) && string.Equals(stub, source, StringComparison.OrdinalIgnoreCase);
        // Windows refuses to rename a folder while another program (a virus scanner, the indexer) reads one of the files just written in it.
        for (var tries = 0; ; tries++)
            try
            {
                Directory.Move(building, target);
                return target;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (File.Exists(Path.Combine(target, Stamp)))
                {
                    // Another process moved the same plan into place first.
                    try { Directory.Delete(building, recursive: true); } catch (Exception f) when (f is IOException or UnauthorizedAccessException) { }
                    return target;
                }
                // It never let go: this process reads its own copy, which is whole.
                if (tries == 20) return building;
                Thread.Sleep(100);
            }
    }

    /// <summary>
    /// A spell that runs its 1.0.0.132 script keeps the 1.0.0.132 <c>CastType</c> where the two releases give it another one: the cast
    /// type decides how the engine flies the spell (2 is the chain the script's hops ride on), and a 132 script written for one does not
    /// work on the other. Today that is Spell Flux alone (132 a chain, 150 a plain missile SpellFluxMissile, whose 150 script is not
    /// shipped): with the 150 cast type Ryze's E hit one unit and never bounced. The record itself stays the 1.0.0.150 one, so the rest of its
    /// numbers are the release's (Spell Flux: mana 60 / 70 / 80 / 90 / 100, missile speed 1000, its cast time, its 1% mana Effect3; the 132
    /// record charged 60 / 75 / 90 / 105 / 120 and flew at 1300); only the cast type is the 132 one (<see cref="ScriptCastType"/>, which
    /// <c>BbChampionModule.CastType</c> reads). A spell with a written script keeps the 150 cast type.
    /// </summary>
    private void KeepCastTypeOfTheScript(IDictionary<string, string> spells, IReadOnlyDictionary<string, string> authored)
    {
        var scripts = CaseInsensitivePaths.Resolve(Path.Combine(ScriptsRoot!, "DATA", "Spells"));
        if (!Directory.Exists(scripts)) return;
        var castType = InibinReader.KeyHash("SpellData*CastType");
        foreach (var (name, source) in spells.ToArray())
        {
            if (!name.EndsWith(".inibin", StringComparison.OrdinalIgnoreCase)) continue;
            var stem = name[..^".inibin".Length];
            if (authored.ContainsKey(stem + ".luaobj")) continue;
            var old = Path.Combine(scripts, name);
            if (!File.Exists(old) || !File.Exists(Path.Combine(scripts, stem + ".luaobj")) || source == old) continue;
            try
            {
                var before = InibinReader.Load(old).TryGetValue(castType, out var a) ? a.AsClientInt() : 0;
                var now = InibinReader.Load(source).TryGetValue(castType, out var b) ? b.AsClientInt() : 0;
                if (before != now) ScriptCastTypes[stem] = before;
            }
            catch (InibinException)
            {
                // An unreadable record stays as the release has it.
            }
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> ScriptCastTypes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The 1.0.0.132 <c>CastType</c> of a spell that runs its 1.0.0.132 script while the 1.0.0.150 record gives it another (Spell Flux: 2), or
    /// null. Filled when the merged folder is planned, which every read of a spell record goes through first.
    /// </summary>
    public static int? ScriptCastType(string spellName) => ScriptCastTypes.TryGetValue(spellName, out var castType) ? castType : null;

    /// <summary>
    /// A spell that runs its 1.0.0.132 script keeps the 1.0.0.132 default hit effects (<c>HaveHitEffect</c>/<c>HitEffectName</c>/<c>HaveHitBone</c>/
    /// <c>HitBoneName</c> and <c>HaveAfterEffect</c>/<c>AfterEffectName</c>, which the server's default hit pass draws on each unit the spell hits)
    /// where 1.0.0.150 switched one off and the 1.0.0.150 stub of the spell preloads that very particle. Evidence: Riot moved these effects
    /// out of the records into the scripts between the two releases (Starcall: 132 HaveHitEffect 1 Starcall_tar.troy, 150 HaveHitEffect 0
    /// and the stub preloads starcall_tar.troy; the same for Pick a Card's Roulette_hit, Skarner's Impale, Sona's power chords, Swain's
    /// Ravenous Flock, Amumu's Tantrum). The 150 script that draws the particle is not shipped, the 132 script never draws it (its record did),
    /// so with the 150 record the effect was lost. A particle the 150 stub does not preload was dropped by Riot (Astral Blessing's
    /// Global_Heal, Rumble's flamethrower impact) and stays off. A spell with a written script keeps the 150 record: the script draws its own.
    /// </summary>
    private void KeepDefaultEffectsOfTheScript(IDictionary<string, string> spells, IReadOnlyDictionary<string, string> authored,
        IReadOnlyDictionary<string, string> stubs)
    {
        var scripts = CaseInsensitivePaths.Resolve(Path.Combine(ScriptsRoot!, "DATA", "Spells"));
        if (!Directory.Exists(scripts)) return;
        foreach (var (name, source) in spells.ToArray())
        {
            if (!name.EndsWith(".inibin", StringComparison.OrdinalIgnoreCase)) continue;
            var stem = name[..^".inibin".Length];
            if (authored.ContainsKey(stem + ".luaobj")) continue;
            var old = Path.Combine(scripts, name);
            if (!File.Exists(old) || !File.Exists(Path.Combine(scripts, stem + ".luaobj")) || source == old) continue;
            if (!stubs.TryGetValue(stem + ".luaobj", out var stub) || !File.Exists(stub)) continue;
            try
            {
                var before = InibinReader.Load(old);
                var now = InibinReader.Load(source);
                var preloads = StubText(stub);
                var hit = DefaultHit(before) is { } h && DefaultHit(now) is null && preloads.Contains(h.Effect.ToLowerInvariant(), StringComparison.Ordinal) ? h : ((string, string?)?)null;
                var after = DefaultAfter(before) is { } a && DefaultAfter(now) is null && preloads.Contains(a.ToLowerInvariant(), StringComparison.Ordinal) ? a : null;
                if (hit is not null || after is not null) ScriptDefaultEffectsByName[stem] = (hit, after);
            }
            catch (InibinException)
            {
                // An unreadable record stays as the release has it.
            }
        }
    }

    // Bound to the holder and targeting him in the 1.0.0.151 and 152 replays: DarkBinding_tar 437 of 437, CurseBandages 232, pantheon_aoz_passive 136 (C_BUFFBONE_GLB_CENTER_LOC twice).
    private static readonly HashSet<string> HolderTargetTorches = new(StringComparer.OrdinalIgnoreCase)
    {
        "DarkBinding_tar.troy", "CurseBandages.troy", "pantheon_aoz_passive.troy",
    };

    /// <summary>
    /// A buff that runs its 1.0.0.132 script keeps the activation particle the 1.0.0.150 template no longer hands the client. Between 132 and
    /// 150 Riot took the <c>AutoBuffActivateEffect</c> slot off some buff templates and drew the particle from the (unshipped) 150 script: the
    /// 150 stub preloads it and has the slot empty, so the stock client no longer paints it on the add and the 132 script never creates it.
    /// Riot's 1.0.0.151 traffic (150/replays/151, same protocol) carries these particles as server effects bound to the holder (target 0):
    /// soraka_astralBless_buf 340 times, SonaRotShield_buf 652, SonaSongofDiscord_tarB 384, olaf_waterLog_Slow 699, LuxLightstrike_mis 541,
    /// AcidTrail_buf 230, DarkBinding_tar 135, Global_Spellimmunity 83, CurseBandages 35, SoulShackle_buf 31, Fizz_UltimateMissile_Orbit 11.
    /// Such a slot is turned off in the merged script and the script creates the particle in <c>OnBuffActivate</c> (on the slot's
    /// <c>AutoBuffActivateAttachBoneName</c>) and removes it in <c>OnBuffDeactivate</c>. A slot the 150 stub neither keeps nor preloads
    /// (the wards' ICU.troy, ShyvanaIDDamage's corki_fire_buf) was dropped by Riot and stays off. A written script draws its own.
    /// Riot's scripts named the holder as the target of some of them (<see cref="HolderTargetTorches"/>), with the slot's bone on both ends.
    /// </summary>
    private Dictionary<string, List<(string Slot, string Effect, string? Bone)>> ServerTorchesOfTheScript(IDictionary<string, string> spells,
        IReadOnlyDictionary<string, string> authored, IReadOnlyDictionary<string, string> stubs)
    {
        var found = new Dictionary<string, List<(string Slot, string Effect, string? Bone)>>(StringComparer.OrdinalIgnoreCase);
        var scripts = CaseInsensitivePaths.Resolve(Path.Combine(ScriptsRoot!, "DATA", "Spells"));
        if (!Directory.Exists(scripts)) return found;
        foreach (var (name, source) in spells.ToArray())
        {
            if (!name.EndsWith(".luaobj", StringComparison.OrdinalIgnoreCase) || authored.ContainsKey(name)) continue;
            if (!stubs.TryGetValue(name, out var stub) || !File.Exists(stub) || string.Equals(stub, source, StringComparison.OrdinalIgnoreCase)) continue;
            var before = LuaObjectReader.Load(source);
            if (before.Status != LuaLoadStatus.Success) continue;
            List<(string Slot, string Effect, string? Bone)>? torches = null;
            LuaLoadResult? now = null;
            string? preloads = null;
            for (var index = 1; index <= 4; index++)
            {
                var slot = index == 1 ? "AutoBuffActivateEffect" : $"AutoBuffActivateEffect{index}";
                if (GlobalText(before, slot) is not { Length: > 0 } effect || !effect.EndsWith(".troy", StringComparison.OrdinalIgnoreCase)) continue;
                now ??= LuaObjectReader.Load(stub);
                if (now.Status != LuaLoadStatus.Success) break;
                var kept = false;
                for (var other = 1; other <= 4 && !kept; other++)
                    kept = string.Equals(GlobalText(now, other == 1 ? "AutoBuffActivateEffect" : $"AutoBuffActivateEffect{other}"), effect,
                        StringComparison.OrdinalIgnoreCase);
                preloads ??= StubText(stub);
                if (kept || !preloads.Contains(effect.ToLowerInvariant(), StringComparison.Ordinal)) continue;
                // A patch that sets the slot itself draws the particle its own way (Morgana's Blackthorn skin swaps DarkBinding_tar for its variant).
                if (PatchSetsGlobal(name, slot)) continue;
                var bone = GlobalText(before, index == 1 ? "AutoBuffActivateAttachBoneName" : $"AutoBuffActivateAttachBoneName{index}");
                (torches ??= []).Add((slot, effect, bone is { Length: > 0 } ? bone : null));
            }
            if (torches is not null) found[name] = torches;
        }
        return found;
    }

    /// <summary>Whether the patch of <paramref name="scriptFileName"/> (Patches/&lt;Name&gt;.lua) sets the plain global <paramref name="global"/>.</summary>
    private static bool PatchSetsGlobal(string scriptFileName, string global)
    {
        if (PatchFor(scriptFileName) is not { } patch) return false;
        var patches = LuaTableSource.Load(File.ReadAllText(patch), patch);
        if (patches.Status != LuaLoadStatus.Success || !patches.Globals.TryGetValue("Patches", out var list)) return false;
        return Items(list).Any(entry => entry is LuaValue.Map map && Text(map, "Global") == global && Field(map, "Value") is not null &&
            Field(map, "Function") is null);
    }

    private static string? GlobalText(LuaLoadResult loaded, string key) =>
        loaded.Globals.TryGetValue(key, out var value) && value is LuaValue.String text ? text.Value : null;

    /// <summary>The merged script <paramref name="path"/> with its server torches (<see cref="ServerTorchesOfTheScript"/>) written in.</summary>
    private static void WithServerTorches(string path, IReadOnlyList<(string Slot, string Effect, string? Bone)> torches)
    {
        if (!File.Exists(path)) return;
        var patch = new StringBuilder("Patches = {\n");
        var create = new StringBuilder();
        var remove = new StringBuilder();
        for (var i = 0; i < torches.Count; i++)
        {
            var (slot, effect, bone) = torches[i];
            var id = $"ServerTorch150_{i + 1}";
            patch.Append("  { Global = \"").Append(slot).Append("\", Value = \"\" },\n");
            create.Append("    { Function = BBSpellEffectCreate, Params = { BindObjectVar = \"Owner\", EffectName = \"").Append(effect)
                .Append("\", Flags = 0, EffectIDVar = \"").Append(id).Append("\", EffectIDVarTable = \"InstanceVars\", ");
            if (bone is not null) create.Append("BoneName = \"").Append(bone).Append("\", ");
            if (HolderTargetTorches.Contains(effect))
            {
                create.Append("TargetObjectVar = \"Owner\", ");
                if (bone is not null) create.Append("TargetBoneName = \"").Append(bone).Append("\", ");
            }
            create.Append("SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },\n");
            remove.Append("    { Function = BBSpellEffectRemove, Params = { EffectIDVar = \"").Append(id).Append("\", EffectIDVarTable = \"InstanceVars\" } },\n");
        }
        patch.Append("  { Global = \"OnBuffActivateBuildingBlocks\", Append = {\n").Append(create).Append("  } },\n");
        patch.Append("  { Global = \"OnBuffDeactivateBuildingBlocks\", Append = {\n").Append(remove).Append("  } },\n}\n");
        var file = Path.Combine(Path.GetTempPath(), $"amberline-server-torch-{Environment.ProcessId}-{Guid.NewGuid():N}.lua");
        File.WriteAllText(file, patch.ToString());
        try
        {
            var text = ComposePatched(path, file);
            File.WriteAllText(path, text);
        }
        finally { File.Delete(file); }
    }

    private static string StubText(string path) => System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(path)).ToLowerInvariant();

    private static bool RecordFlag(InibinData raw, string key) => raw.TryGetValue(InibinReader.KeyHash(key), out var value) &&
        (value.Kind == InibinValueKind.Boolean ? value.Boolean
            : value.Kind == InibinValueKind.String ? double.TryParse(value.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed) && parsed != 0.0
            : value.IsNumeric && value.AsDouble() != 0.0);

    private static string RecordText(InibinData raw, string key) =>
        raw.TryGetValue(InibinReader.KeyHash(key), out var value) && value.Kind == InibinValueKind.String ? value.AsString() : "";

    // The same reading as SpellData.DefaultHitEffect / DefaultAfterEffect (host GameData).
    private static (string Effect, string? Bone)? DefaultHit(InibinData raw) =>
        RecordFlag(raw, "SpellData*HaveHitEffect") && RecordText(raw, "SpellData*HitEffectName") is { Length: > 0 } effect
            ? (effect, RecordFlag(raw, "SpellData*HaveHitBone") && RecordText(raw, "SpellData*HitBoneName") is { Length: > 0 } bone ? bone : null)
            : null;

    private static string? DefaultAfter(InibinData raw) =>
        RecordFlag(raw, "SpellData*HaveAfterEffect") && RecordText(raw, "SpellData*AfterEffectName") is { Length: > 0 } effect ? effect : null;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ((string Effect, string? Bone)? Hit, string? After)> ScriptDefaultEffectsByName =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The 1.0.0.132 default hit and after effects a spell running its 1.0.0.132 script keeps (<see cref="KeepDefaultEffectsOfTheScript"/>), or
    /// null when the 1.0.0.150 record's own are used. Filled when the merged folder is planned.
    /// </summary>
    public static ((string Effect, string? Bone)? Hit, string? After)? ScriptDefaultEffects(string spellName) =>
        ScriptDefaultEffectsByName.TryGetValue(spellName, out var effects) ? effects : null;

    private const string Stamp = "merged.plan";

    private HashSet<string>? _clientScripts;
    private HashSet<string>? _clientSpellRecords;

    /// <summary>
    /// Whether this release's own files hold a spell record (<c>.inibin</c>) of this name: DATA/Spells and the characters'
    /// Characters/&lt;name&gt;/Spells, without the 1.0.0.132 records the server scripts bring. The 1.0.0.150 client throws on a
    /// ChangeSlotSpellData that names a spell it has no record for (Patch150Wire.ToClient).
    /// </summary>
    public bool ClientHasSpellRecord(string name)
    {
        if (_clientSpellRecords is null)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var own = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", "Spells"));
            if (Directory.Exists(own))
                foreach (var file in Directory.EnumerateFiles(own, "*.inibin")) names.Add(Path.GetFileNameWithoutExtension(file));
            foreach (var folder in CharacterSpellFolders())
                foreach (var file in Directory.EnumerateFiles(folder, "*.inibin")) names.Add(Path.GetFileNameWithoutExtension(file));
            _clientSpellRecords = names;
        }
        return _clientSpellRecords.Contains(name);
    }

    /// <summary>
    /// Whether the client of this release has a script of this name, the test the stock client's buff hash map makes (the names of the
    /// <c>.luaobj</c> files of Spells and Items, here with the seven characters' Characters/&lt;name&gt;/Spells). Null when the release needs no
    /// merged folder: then <see cref="GameData.HasClientBuff"/>'s listing is the client's. On a merged release the listing also holds the 132
    /// scripts the 150 client dropped and the hand-written ones, which the 150 client does not know; this answers from the 150 files alone.
    /// </summary>
    public bool? ClientHasScript(string name)
    {
        if (MergedData is null) return null;
        if (_clientScripts is null)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var folder in new[] { "Spells", "Items" })
            {
                var own = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", folder));
                if (Directory.Exists(own))
                    foreach (var file in Directory.EnumerateFiles(own, "*.luaobj")) names.Add(Path.GetFileNameWithoutExtension(file));
            }
            foreach (var folder in CharacterSpellFolders())
                foreach (var file in Directory.EnumerateFiles(folder, "*.luaobj")) names.Add(Path.GetFileNameWithoutExtension(file));
            _clientScripts = names;
        }
        return _clientScripts.Contains(name);
    }
}

/// <summary>Port 1.0.0.150: the client's buff names (<see cref="GameDataPaths.ClientHasScript"/>), the 132 listing when the release needs no merge.</summary>
public static class ClientBuffNames
{
    public static bool ClientKnowsBuff(this GameData data, string name) => data.Paths.ClientHasScript(name) ?? data.HasClientBuff(name);
}
