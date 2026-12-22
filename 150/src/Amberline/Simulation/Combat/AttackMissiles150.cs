using Amberline.Data;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Combat;

/// <summary>
/// Patch 150: the flight speed of a champion's own basic attack. The client flies a missile only for CastType 1, 2 and 3, so the
/// MissileSpeed of a CastType 0 attack record is unused data and the attack lands at its cast frame. Draven's records are CastType 0 as well,
/// but his script throws the axe as a spell of its own when the attack leaves (the 1.0.0.150 stubs of DravenBasicAttack, DravenBasicAttack2 and
/// DravenCritAttack preload DravenAttackP_R, _L and _RC, and Riot's server sent that missile after each 0x1A): his hit waits for its flight.
/// </summary>
internal static class AttackMissiles150
{
    private static readonly Dictionary<string, string> ThrownAttacks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DravenBasicAttack"] = "DravenAttackP_R",
    };

    internal static double Speed(string attackName, GameData gameData)
    {
        var record = gameData.Spell(attackName);
        if (BbChampionModule.CastType(record) is not (1 or 2 or 3))
        {
            if (!ThrownAttacks.TryGetValue(attackName, out var thrown) || !gameData.HasSpell(thrown)) return 0.0;
            record = gameData.Spell(thrown);
        }
        return record.MissileSpeed;
    }
}
