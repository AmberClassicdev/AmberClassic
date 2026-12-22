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
-- The multiplicative stat, behind the strongest slow at 35 %: Riot's replays (1.0.0.146 to 152, replicated speeds) leave exactly 0.5 / 0.45 / 0.4 /
-- 0.35 / 0.3 of a hero not slowed yet, whatever the hero's own bonuses, and of 39 already slowed heroes 27 fit this rule alone and none fits a sum
-- (0.573 in 1.0.0.150, 0.43 with a 35 % and a 70 % slow).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "RengarESlow", DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src2Var = "Duration", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Share", MathOp = MO_DIVIDE } },
  { Function = BBIf, Params = { Src1Var = "Share", Value2 = 1, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 1 } },
  } },
  { Function = BBMath, Params = { Src1Var = "Share", Src2Var = "Slow", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Mod", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Mod", Delta = 0 } },
}
