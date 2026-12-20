namespace Amberline.Data;

/// <summary>The release line's part of <see cref="GameData"/> (the 1.0.0.126 line keeps its own copy of this file).</summary>
public sealed partial class GameData
{
    /// <summary>
    /// A cast time this line sets for a spell over the one its spell data gives. The recorded 1.0.0.132 games (20 December 2026, 30 games with
    /// Jarvan IV, 10 362 of his casts) show three of his spells cast slower than the client's files give, the only such spells among the 21
    /// champions of that pass: Dragon Strike 0.4 s (1 708 casts; the files give 0.25 s), Cataclysm's attack 0.4 s (245; the files 0.3 s) and
    /// Demacian Standard, an Instacast, announced with 0.115 s (its designer cast time; it still runs at once). Why retail's server differed from
    /// the shipped files is not known. Spell names are compared without case.
    /// </summary>
    private static double? LineCastTime(string spellName) => spellName.ToLowerInvariant() switch
    {
        "jarvanivdragonstrike" => 0.4,
        "jarvanivcataclysmattack" => 0.4,
        "jarvanivdemacianstandard" => 0.115,
        _ => null,
    };
}
