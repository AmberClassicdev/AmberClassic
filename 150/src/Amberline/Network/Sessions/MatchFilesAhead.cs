using Amberline.Data;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Network.Sessions;

/// <summary>
/// NOT RETAIL (server time, 22 December 2026). Reads, while the players load, the files a match otherwise first needs inside a step: the lists of
/// spells and particles, the death recap's tables and the scripts of the spells its champions hold. Every match logged on the server had one slow
/// step (110 to 270 ms) near 1:40, when the bots cast their first spells on the jungle camps. It only fills what is read once and kept.
/// </summary>
public static class MatchFilesAhead
{
    public static void Read(GameData data, IEnumerable<SessionParticipant> participants)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(participants);
        _ = data.SpellInibinNames;
        _ = data.HasClientParticle("none");
        DeathRecapOrigin.Prepare();
        foreach (var seat in participants)
        {
            if (data.OptionalChampion(seat.ChampionName) is not { } champion) continue;
            foreach (var spell in champion.SpellNames)
                if (!string.IsNullOrWhiteSpace(spell)) BbScriptSet.Shipped(data.Paths, spell);
        }
    }
}
