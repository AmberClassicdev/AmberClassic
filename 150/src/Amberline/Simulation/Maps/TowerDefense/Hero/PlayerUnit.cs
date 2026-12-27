using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>
/// The plain unit every player moves, the same for all: no spells, no summoner spells, no levels. The client only seats a champion, so each seat loads
/// <see cref="Seat"/> and wears the unit from the first step on; 150/tools/towerdefense/unite.py gives that seat the unit's portrait and name.
/// </summary>
public static class PlayerUnit
{
    /// <summary>The unit shown, a folder of DATA/Characters. unite.py names the same one.</summary>
    public const string Skin = "Blue_Minion_Wizard";

    /// <summary>The champion under it. Neither a tower nor an enemy shows it, and its passive does nothing without its spells.</summary>
    public const string Seat = "Lux";

    /// <summary>The empty button of the towers' menu (pack.py), for every slot the player has no use of.</summary>
    internal const string NoSpell = "TDTowerNone";
    private const byte CastOpcode = 0xA3;

    /// <summary>What every seat loads, whatever a launcher or a roster asks for; null outside the mode.</summary>
    public static string? ImposedSeat => TowerDefenseMode.Enabled ? Seat : null;

    /// <summary>Puts the unit and its empty spellbook on a seat.</summary>
    internal static void Wear(TowerDefenseEngine engine, Entity seat) =>
        engine.Units.RunLevelBlock("BBPushCharacterData", new BbTable { ["TargetVar"] = "Seat", ["SkinName"] = Skin, ["OverrideSpells"] = true },
            new BbTable { ["Seat"] = seat }, seat);

    /// <summary>Takes back the point of the first level and the summoner spells, once the client is in the game.</summary>
    internal static void EmptySlots(TowerDefenseEngine engine, Entity seat)
    {
        seat.SkillPoints = 0;
        // The client loads with two summoner spells: their slots are emptied here, and by the session for a client that comes back.
        seat.SummonerSpells = [NoSpell, NoSpell];
        for (byte slot = 0; slot < 2; slot++) engine.SendTo(seat, SpellPackets.ChangeSlotSpellName(seat.NetId, slot, NoSpell, isSummoner: true));
        for (byte slot = 0; slot < 4; slot++) engine.SendTo(seat, SpellPackets.UpgradeSpellAnswer(seat.NetId, slot, 0, 0));
    }

    /// <summary>A press of a summoner slot: nothing answers it.</summary>
    internal static bool IsSummonerCast(byte[] packet) => packet.Length > 5 && packet[0] == CastOpcode && (packet[5] & 1) != 0;
}
