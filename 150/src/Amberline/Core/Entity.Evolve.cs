namespace Amberline.Core;

/// <summary>
/// Patch 150: spell evolution (Kha'Zix). The 1.0.0.150 client replicates two hero fields, <c>mEvolvePoints</c> (points left to
/// spend) and <c>mEvolveFlag</c> (one bit per evolved champion slot, 0-3), CLIENT_ONLY bits 3 and 4. Its evolve key sends
/// NPC_UpgradeSpellReq with the evolve byte set, only while <c>mEvolvePoints</c> is above 0 and the slot's bit is clear
/// (150/tools/protocol/PROTOCOL-150.md, « Évolution des sorts »). Who earns points is left to the champion's scripts.
/// </summary>
public sealed partial class Entity
{
    /// <summary>Evolution points not spent yet (<c>mEvolvePoints</c>).</summary>
    public int EvolvePoints { get; set; }

    /// <summary>Evolved champion slots, bit <c>slot</c> (<c>mEvolveFlag</c>).</summary>
    public uint EvolveFlags { get; set; }

    /// <summary>Whether the champion slot (0-3) is evolved.</summary>
    public bool IsEvolved(int slot) => (uint)slot < 32 && (EvolveFlags >> slot & 1u) != 0;
}
