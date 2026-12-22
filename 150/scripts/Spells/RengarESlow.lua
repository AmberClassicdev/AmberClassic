-- Rengar, Bola Strike: the slow, recovering to nothing over Duration seconds (see RengarEFinal.lua). After the empowered bola it is full
-- while the root holds and recovers over the rest (RengarEFinalMAX.lua). The bola's hit effect is RengarE_tar (this stub preloads it),
-- sent without a target object (545 of 545 in the 1.0.0.150, 151 and 152 replays).
-- NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Slow", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarE_tar.troy", Flags = 0, EffectIDVar = "Fx",
      TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
}
-- The additive stat, added to the holder's own bonuses, not a multiplicative slow: Riot's replays (1.0.0.151, replicated speeds) leave
-- 0.524 to 0.528; 0.6 x 0.5 with an item slow, where a multiplicative slow leaves the same share on everyone.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "RengarESlow", DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src2Var = "Duration", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Share", MathOp = MO_DIVIDE } },
  { Function = BBIf, Params = { Src1Var = "Share", Value2 = 1, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 1 } },
  } },
  { Function = BBMath, Params = { Src1Var = "Share", Src2Var = "Slow", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Mod", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Mod", Delta = 0 } },
}
