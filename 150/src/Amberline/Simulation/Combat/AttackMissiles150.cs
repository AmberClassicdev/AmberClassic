using Amberline.Core;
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

    /// <summary>
    /// The flight speed of one swing in attack <paramref name="slot"/>. The client flies the missile of the attack spell its slot byte names, and
    /// each of those records has its own MissileSpeed: of the 1.0.0.150 records only the crits of Graves (3400 against 3000), Lulu (1600 against
    /// 1450) and Zyra (2000 against 1700) differ from their base attack, and the small Twisted Treeline wraith, whose second and third attacks
    /// fly nothing. Riot's 1.0.0.150-154 replays: Graves's crits land 0.029 s (+-0.003, 196 pairs of neighbouring swings on one target) sooner
    /// than his other attacks, against 0.003 s for the ten marksmen whose crits fly at the base speed (2485 pairs). A unit whose speed a script
    /// set, whose attack a script overrides or whose base attack flies nothing keeps <see cref="Entity.MissileSpeed"/>.
    /// </summary>
    internal static double ForSwing(Entity attacker, GameData gameData, int slot)
    {
        if (slot <= 0 || slot >= SlotSpells.Length || SlotSpells[slot] is not { } names || CombatRules.HasAttackOverride(attacker) ||
            attacker.ScriptCharacterData is { OverrideSpells: true }) return attacker.MissileSpeed;
        var character = attacker.UnitType == UnitType.Hero ? attacker.ChampionName
            : attacker.Kind is EntityKind.Monster or EntityKind.Neutral ? attacker.Name : null;
        if (string.IsNullOrEmpty(character) || gameData.OptionalChampion(character) is not { } record) return attacker.MissileSpeed;
        var baseAttack = character + "BasicAttack";
        if (!gameData.HasSpell(baseAttack) || !FliesItself(baseAttack, gameData) || attacker.MissileSpeed != Speed(baseAttack, gameData))
            return attacker.MissileSpeed;
        var spell = record.Raw.TryGetValue(InibinReader.KeyHash("Data*" + names.Key), out var value) && value.Kind == InibinValueKind.String
            ? value.AsString() : character + names.Suffix;
        return gameData.HasSpell(spell) ? Speed(spell, gameData) : attacker.MissileSpeed;
    }

    // The attack spell of each slot in the server's numbering (HeroAttackTimings.AttackSlotNames): the record's key, and the name the 150
    // character loader builds where the record has none.
    private static readonly (string Key, string Suffix)?[] SlotSpells =
    [
        ("BaseAttack", "BasicAttack"), ("ExtraAttack1", "BasicAttack2"), ("ExtraAttack2", "BasicAttack3"), ("ExtraAttack3", "BasicAttack4"),
        ("CritAttack", "CritAttack"),
    ];

    private static bool FliesItself(string attackName, GameData gameData) =>
        BbChampionModule.CastType(gameData.Spell(attackName)) is 1 or 2 or 3;
}
