using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>
/// The plain unit every player moves, the same for all: it only builds. No attack, no spells, no levels, no shop. The client only seats a champion, so each seat loads
/// <see cref="Seat"/> and wears the unit from the first step on; 150/tools/towerdefense/unite.py gives that seat the unit's portrait and name.
/// </summary>
public static class PlayerUnit
{
    /// <summary>The unit shown, a folder of DATA/Characters. unite.py names the same one.</summary>
    public const string Skin = "Blue_Minion_Wizard";

    /// <summary>The champion under it. Neither a tower nor an enemy shows it, and its passive does nothing without its spells.</summary>
    public const string Seat = "Lux";

    /// <summary>What the unit is drawn larger by: 0.3 is 30 % more than the game's own minion.</summary>
    public const double Growth = 0.3;

    /// <summary>The empty button of the towers' menu (pack.py), for the two summoner slots.</summary>
    private const string NoSpell = "TDTowerNone";

    private const byte CastOpcode = 0xA3;

    /// <summary>What every seat loads, whatever a launcher or a roster asks for; null outside the mode.</summary>
    public static string? ImposedSeat => TowerDefenseMode.Enabled ? Seat : null;

    /// <summary>Puts the unit on a seat. The four spells stay the champion's own, which unite.py makes blank: a slot that held any other goes on grey in a tower's menu.</summary>
    internal static void Wear(TowerDefenseEngine engine, Entity seat) =>
        engine.Units.RunLevelBlock("BBPushCharacterData", new BbTable { ["TargetVar"] = "Seat", ["SkinName"] = Skin, ["OverrideSpells"] = false },
            new BbTable { ["Seat"] = seat }, seat);

    /// <summary>Once the client is in the game: the unit's size, and none of a champion's attack, mana and spells.</summary>
    internal static void Settle(TowerDefenseEngine engine, Entity seat)
    {
        engine.Spells.Buffs.Add(seat, "PlayerUnit", BuffType.Internal, 100000.0, seat.NetId, new BuffPayload { ScaleSkinCoef = Growth, MaxMpMult = -1.0 });
        engine.Units.Buffs?.SetSpawnStatuses(seat, [BbSetStatus.SetCanAttack]);
        seat.SkillPoints = 0;
        // The client loads with two summoner spells: their slots are emptied here, and by the session for a client that comes back.
        seat.SummonerSpells = [NoSpell, NoSpell];
        for (byte slot = 0; slot < 2; slot++) engine.SendTo(seat, SpellPackets.ChangeSlotSpellName(seat.NetId, slot, NoSpell, isSummoner: true));
        for (byte slot = 0; slot < 4; slot++) engine.SendTo(seat, SpellPackets.UpgradeSpellAnswer(seat.NetId, slot, 0, 0));
    }

    /// <summary>A press of a summoner slot: nothing answers it.</summary>
    internal static bool IsSummonerCast(byte[] packet) => packet.Length > 5 && packet[0] == CastOpcode && (packet[5] & 1) != 0;
}
