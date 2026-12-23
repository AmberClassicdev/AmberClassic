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

    /// <summary>
    /// The 1.0.0.132 client's record fix-up after the load (0x822fb0) keeps <c>MissileSpeed</c> within 0 to 5000. Hate Spike's bolt ships 10000,
    /// the only record over the cap, and the recorded games (265 games, 22 December 2026) fly it at 5000: with a server step of 1/30 s its hit
    /// waits one step from 167 units on (212 of 234 hits at 165 to 330 units, 3 of 171 under 165).
    /// </summary>
    static partial void LineMissileSpeed(ref double speed) => speed = Math.Clamp(speed, 0.0, 5000.0);

    /// <summary>
    /// How many times <c>Data*AttackSpeedPerLevel</c> counts at a level: one less than the level, where every other per-level value counts the level
    /// itself. Recorded 1.0.0.132 games (136 games, 22 December 2026, the replicated mAttackSpeedMod): exactly 1.0 on 813 of the level 1 blocks, and at
    /// levels 2 to 18 exactly 1 + gain x (level - 1) on 2 416 blocks against none for gain x level. The time between two attacks agrees: 18 377
    /// intervals run 21 to 24 ms over the period of (level - 1) at every level, the server's step, and up to 59 ms over the other.
    /// </summary>
    private static int AttackSpeedLevels(int level) => level - 1;
}
