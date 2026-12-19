using Amberline.Core;
using Amberline.Data;

namespace Amberline.Simulation.BehaviorTrees;

/// <summary>
/// Batch 481b: the capture guardian's shot. Only the guardian casts <c>OdinGuardianSpellAttack</c> (its ExtraSpell1, cast by its Spell1
/// <c>OdinGuardianSpellAttackCast</c>), so the name alone selects the shot. Batch 501: the Spell1 cast is its tower tree's CastUnitSpell of
/// slot 0 (OdinTowerCastAbility0); the shot's facts stay here, in the cast path every caller of that slot goes through.
/// </summary>
/// <remarks>1.0.0.150 copy of host/src/Amberline/Simulation/BehaviorTrees/OdinGuardianShot.cs: <see cref="Spell"/> changes.</remarks>
internal static class OdinGuardianShot
{
    public const string AttackSpell = "OdinGuardianSpellAttack";
    private const string Model = "OdinNeutralGuardian";

    /// <summary>
    /// The height the guardian's missile leaves from, above its ground point: the bind-pose height of the spell's
    /// <c>SpellData*MissileBoneName</c> bone (the crystal, 333.9 units) in the guardian's skeleton. Zero for any other spell.
    /// Reconstruction: the retail client starts a line or homing missile at that joint when the cast does not override its position
    /// (<c>DoCast_ClientAndServer</c>, BbChampionModule.cs <c>OverrideCastPositionFlag</c>), and the replicated missile position follows the
    /// server on every refresh. The bind pose is used (no animation), and the fall to the target's ground is linear in the distance flown
    /// (<c>BbSpellProjectile.HeightAt</c>); the retail flight path past the joint is not recovered.
    /// </summary>
    public static double LaunchHeight(string spell, SpellData data)
    {
        if (spell != AttackSpell || data.RawText("SpellData*MissileBoneName") is not { Length: > 0 } bone) return 0.0;
        var skeleton = GameDataPaths.Default.Data($"Characters/{Model}/{Model}.skl");
        return SkeletonFile.BindOrigin(skeleton, bone)?.Y ?? 0.0;
    }

    /// <summary>
    /// The spell whose missile the client draws for the guardian's shot: <c>OdinGuardianSpellAttack</c> itself in 1.0.0.150.
    /// The 1.0.0.132 copy (host/) gave a team-owned guardian <c>OdinChaosGuardianBasicAttack</c> or <c>OdinOrderGuardianBasicAttack</c>
    /// (Batch 481b, a reconstruction from the 126 client's files). Release 0.0.0.133 ships neither record (its Data/Spells and
    /// Characters/OdinNeutralGuardian hold only <c>OdinGuardianSpellAttack</c> and <c>OdinNeutralGuardianBasicAttack</c>), so the 150 client
    /// had no spell for that hash: the MissileReplication's cast info named a spell it never loaded (map 8 capture, 19/12: 910 of 1430
    /// missiles). The 150 files name one missile for the shot, <c>OrderTurretFire_mis.troy</c>, whichever team fires it; no team variant
    /// is invented.
    /// </summary>
    public static string Spell(Entity caster, string spell) => spell;
}
