-- NOT RETAIL. UrgotSwapTarget (1.0.0.132 script: the mark on the champion Urgot trades places with) with Battlecast Urgot's beam (skin 3,
-- BattlecastUrgot, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads urgot_battlecast_swap_beam.troy, which has no 132 counterpart. No
-- replay shows this skin: the beam from Urgot to his target for as long as the mark lasts is this file's choice. UrgotSwapDef's stub names the
-- beam too; one beam is drawn, not two.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Attacker", EffectName = "Urgot_Battlecast_Swap_Beam.troy", Flags = 0, EffectIDVar = "SwapBeam",
              EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
              UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
              FacesTarget = false } },
      } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SwapBeam", EffectIDVarTable = "InstanceVars" } },
    } },
}
