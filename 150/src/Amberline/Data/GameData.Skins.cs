using System.Globalization;
using System.Text.RegularExpressions;

namespace Amberline.Data;

public sealed record ChampionSkin(int Id, string DisplayName);

public sealed partial class GameData
{
    private readonly Dictionary<string, IReadOnlyList<ChampionSkin>> _skins = new(StringComparer.Ordinal);
    private Dictionary<string, string>? _labels;

    /// <summary>
    /// Character, skin and bot names the client localizes, read from the shipped fontconfig. NOT RETAIL: a game folder without its
    /// language project (<c>lol_game_client_en_us</c>) has no fontconfig, which retail's deploy always composed into the game. Then
    /// there are no labels: the names fall back to the champions' internal names ("MonkeyKing Bot", "Skin 1") and no hero gets the
    /// bot flag, as the client could not name it either, so the champion list and the host's login still work (batch 657). The empty
    /// answer is not kept: a fontconfig copied in later is read then.
    /// </summary>
    private Dictionary<string, string> Labels
    {
        get
        {
            if (_labels is not null) return _labels;
            var path = Paths.Data("Menu/fontconfig_en_US.txt");
            if (!File.Exists(path)) return new();
            return _labels = Regex.Matches(File.ReadAllText(path),
                    "(?m)^tr\\s+\"(game_(?:character_(?:skin_)?displayname|bot)_[^\"]+)\"\\s*=\\s*\"([^\"]*)\"")
                .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value, StringComparer.Ordinal);
        }
    }

    /// <summary>The highest local skin index looked for; the 1.0.0.150 game's highest is far below it.</summary>
    private const int MaxSkinIndex = 40;

    private readonly Dictionary<(string, int), (InibinData Raw, string Section, string Folder)?> _skinSections = new();

    /// <summary>
    /// 1.0.0.150 line: where a character's skin is described. The 1.0.0.132 game keeps every skin in the character's own inibin, sections
    /// <c>MeshSkin</c> (skin 0) and <c>MeshSkin{id}</c>, with files beside it. The 1.0.0.150 game also has characters laid out one folder per
    /// skin (Ahri, Elise, Khazix, Nidalee and their forms): <c>Characters/&lt;name&gt;/Skins/Base/Base.inibin</c> and
    /// <c>Skins/Skin{NN}/Skin{NN}.inibin</c>, each with one <c>MeshSkin</c> section (SimpleSkin, Skeleton, Texture, SkinScale,
    /// ChampionSkinName, ChampionSkinID) and its files in that folder; their character inibin has no MeshSkin section. Null when the
    /// character has no such skin in either place.
    /// </summary>
    private (InibinData Raw, string Section, string Folder)? SkinSection(string character, int skinId)
    {
        if (_skinSections.TryGetValue((character, skinId), out var cached)) return cached;
        (InibinData, string, string)? found = null;
        var raw = Champion(character).Raw;
        var section = skinId > 0 ? $"MeshSkin{skinId.ToString(CultureInfo.InvariantCulture)}" : "MeshSkin";
        if (raw.TryGetValue(InibinReader.KeyHash($"{section}*SimpleSkin"), out _)) found = (raw, section, $"Characters/{character}");
        else
        {
            var name = skinId > 0 ? $"Skin{skinId.ToString("00", CultureInfo.InvariantCulture)}" : "Base";
            var folder = $"Characters/{character}/Skins/{name}";
            var path = Paths.Data($"{folder}/{name}.inibin");
            if (File.Exists(path)) found = (InibinReader.Load(path, raw: true), "MeshSkin", folder);
        }
        return _skinSections[(character, skinId)] = found;
    }

    /// <summary>
    /// 1.0.0.150 line: the path of a file a skin's section names. In the one-folder-per-skin layout a skin that only changes the texture
    /// names the base mesh and skeleton, which are in <c>Skins/Base</c> only (Nidalee's skins 1 to 3: <c>Skin01</c> holds its inibin and
    /// two textures, and its SimpleSkin is <c>Nidalee.skn</c>), so a file absent from the skin's folder is looked for there.
    /// </summary>
    private string SkinFile((InibinData Raw, string Section, string Folder) skin, string file)
    {
        var own = Paths.Data($"{skin.Folder}/{file}");
        var parent = Path.GetDirectoryName(skin.Folder.Replace('\\', '/'))?.Replace('\\', '/');
        return File.Exists(own) || parent is null || !parent.EndsWith("/Skins", StringComparison.OrdinalIgnoreCase) ? own : Paths.Data($"{parent}/Base/{file}");
    }

    /// <summary>
    /// Local skin indices (the MeshSkin section or Skins folder number), not the global ChampionSkinID catalog numbers. 1.0.0.150 line: the
    /// indices need not be contiguous, so a missing one does not end the list, and a skin laid out in its own folder counts
    /// (<see cref="SkinSection"/>).
    /// </summary>
    public IReadOnlyList<ChampionSkin> Skins(string champion)
    {
        if (_skins.TryGetValue(champion, out var cached)) return cached;
        var skins = new List<ChampionSkin> { new(0, "Default") };
        for (var id = 1; id <= MaxSkinIndex; id++)
        {
            if (SkinSection(champion, id) is not { } skin) continue;
            if (new[] { "SimpleSkin", "Skeleton", "Texture" }.Any(field =>
                !skin.Raw.TryGetValue(InibinReader.KeyHash($"{skin.Section}*{field}"), out var asset) ||
                asset.Kind != InibinValueKind.String ||
                !File.Exists(SkinFile(skin, asset.AsString())))) continue;
            var label = $"game_character_skin_displayname_{champion}_{id.ToString(CultureInfo.InvariantCulture)}";
            skins.Add(new ChampionSkin(id, Labels.GetValueOrDefault(label, $"Skin {id}")));
        }
        return _skins[champion] = skins.AsReadOnly();
    }

    /// <summary>1.0.0.150 line: whether the character's data describes this skin index, in its own inibin or in a skin folder.</summary>
    public bool HasSkinSection(string character, int skinId) => SkinSection(character, skinId) is not null;

    public void ValidateSkin(string champion, int skinId)
    {
        if (skinId < 0 || skinId > 0 && !Skins(champion).Any(skin => skin.Id == skinId))
            throw new ArgumentException($"{champion} has no installed skin with ID {skinId}.", nameof(skinId));
    }

    private readonly Dictionary<(string, int), double> _skinHalfWidths = new();

    /// <summary>
    /// Half the ground width of a unit's bounding box at model scale 1 (batch 256): the client's bounding-box recalculation makes
    /// <c>GameObject.BBox.Size.x</c> and <c>.z</c> both <c>SkinScale * mScaleSkinCoef * (meshX + meshZ) / 2</c>, where meshX and meshZ are the
    /// skin's vertex extents (the mesh box filled from the SKN asset's minimum and maximum), or 25 when the character has no
    /// skin mesh. This is half of that size without the coefficient: <c>SkinScale * (meshX + meshZ) / 4</c>, 12.5 without a mesh. The skin is
    /// the inibin section <c>MeshSkin</c> (skin 0) or <c>MeshSkin{id}</c> (its <c>SimpleSkin</c> file and <c>SkinScale</c>, default 1); a
    /// skin id the character has no section for reads skin 0. (The same extents give the Nexus' attack radius, MapDefinitions.NexusRadius.)
    /// </summary>
    public double SkinHalfWidth(string character, int skinId = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(character);
        if (_skinHalfWidths.TryGetValue((character, skinId), out var cached)) return cached;
        var half = 12.5;
        if (HasCharacterData(character))
        {
            // 1.0.0.150 line: the section may be in the skin's own folder (SkinSection).
            if (((skinId > 0 ? SkinSection(character, skinId) : null) ?? SkinSection(character, 0)) is { } at &&
                at.Raw.TryGetValue(InibinReader.KeyHash($"{at.Section}*SimpleSkin"), out var skin) && skin.Kind == InibinValueKind.String &&
                File.Exists(SkinFile(at, skin.AsString())))
            {
                var (extentX, extentZ) = SknGroundExtents(SkinFile(at, skin.AsString()));
                half = Number(at.Raw, $"{at.Section}*SkinScale", 1.0) * (extentX + extentZ) / 4.0;
            }
        }
        return _skinHalfWidths[(character, skinId)] = half;
    }

    /// <summary>
    /// Batch 582: the bind-pose height of a joint above the unit's ground point at model scale 1: <c>SkinScale</c> times the joint's model-space
    /// origin in the skin's skeleton (<c>MeshSkin</c> or <c>MeshSkin{id}</c> <c>Skeleton</c>, <see cref="SkeletonFile.BindOrigin"/>). Null when the
    /// character, its skeleton or the joint is absent. Ezreal's <c>root</c> is 86.3 up in his skeleton, 94.9 at his SkinScale 1.1.
    /// </summary>
    public double? JointHeight(string character, int skinId, string bone)
    {
        if (string.IsNullOrWhiteSpace(character) || string.IsNullOrWhiteSpace(bone) || !HasCharacterData(character)) return null;
        // 1.0.0.150 line: the section may be in the skin's own folder (SkinSection).
        (InibinData Raw, string Section, string Folder)? own = skinId > 0 && SkinSection(character, skinId) is { } named &&
            named.Raw.TryGetValue(InibinReader.KeyHash($"{named.Section}*Skeleton"), out _) ? named : null;
        if ((own ?? SkinSection(character, 0)) is not { } at) return null;
        if (!at.Raw.TryGetValue(InibinReader.KeyHash($"{at.Section}*Skeleton"), out var skeleton) || skeleton.Kind != InibinValueKind.String) return null;
        return SkeletonFile.BindOrigin(SkinFile(at, skeleton.AsString()), bone)?.Y * Number(at.Raw, $"{at.Section}*SkinScale", 1.0);
    }

    /// <summary>The X and Z vertex extents of an SKN mesh: the magic bytes 33 22 11 00, version, object count; from version 1 a material table (80 bytes
    /// each); the index and vertex counts, 16-bit indices, then 52-byte vertices whose first 12 bytes are the position.</summary>
    private static (double X, double Z) SknGroundExtents(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        if (reader.ReadUInt32() != 0x00112233) throw new InvalidDataException($"{path} is not an SKN mesh");
        var version = reader.ReadUInt16();
        reader.ReadUInt16();
        if (version >= 1) reader.BaseStream.Seek(reader.ReadUInt32() * 80L, SeekOrigin.Current);
        var indices = reader.ReadUInt32();
        var vertices = reader.ReadUInt32();
        reader.BaseStream.Seek(indices * 2L, SeekOrigin.Current);
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        for (var vertex = 0; vertex < vertices; vertex++)
        {
            var x = reader.ReadSingle();
            reader.ReadSingle();
            var z = reader.ReadSingle();
            reader.BaseStream.Seek(40, SeekOrigin.Current);
            (minX, maxX, minZ, maxZ) = (Math.Min(minX, x), Math.Max(maxX, x), Math.Min(minZ, z), Math.Max(maxZ, z));
        }
        return vertices == 0 ? (0.0, 0.0) : (Math.Abs(maxX - minX), Math.Abs(maxZ - minZ));
    }
}
