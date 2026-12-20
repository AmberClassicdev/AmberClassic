-- NOT RETAIL. JaxLeapStrike, Leap Strike (Q) (1.0.0.132 script) with Nemesis Jax (skin 7, jax_immortal.skn, a skin of 1.0.0.133-150): Riot's
-- 1.0.0.150 server sends three more effects at the cast, bound to Jax (replay 97b4… with an enemy Jax of skin 7: 22 of his 22 Leap Strikes;
-- none on the 25 Leap Strikes of the Jaxes of skin 0 and 2): jax_immortal_Q_cas.troy on C_BUFFBONE_GLB_CHEST_LOC, jax_immortal_Q_cas_02.troy
-- with no bone and jax_immortal_Q_cas_03.troy on weapon. The 132 script has no hook at the cast of its own; the patch makes one.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "JaxSkin150" } },
      { Function = BBIf, Params = { Src1Var = "JaxSkin150", Value2 = 7, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "jax_immortal_Q_cas.troy", Flags = 0, EffectIDVar = "ImmortalQ1",
            BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
            UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "jax_immortal_Q_cas_02.troy", Flags = 0, EffectIDVar = "ImmortalQ2",
            TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
            UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "jax_immortal_Q_cas_03.troy", Flags = 0, EffectIDVar = "ImmortalQ3",
            BoneName = "weapon", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
            UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
    } },
}
