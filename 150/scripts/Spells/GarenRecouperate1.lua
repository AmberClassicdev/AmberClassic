-- NOT RETAIL. Perseverance's regeneration, 1.0.0.150 (GarenRecouperateOn.lua runs the passive): 0.5% of Garen's maximum health each second
-- (150 passive text), from one second after it starts. garen_heal.troy shows on Garen while it runs (Riot's 1.0.0.151 replays: 102 adds,
-- 102 effects, each killed with the buff; the 150 stub preloads it).
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "garen_heal.troy", Flags = 0, FOWTeam = TEAM_UNKNOWN,
    SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
    UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Part", EffectIDVarTable = "InstanceVars"}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Part", EffectIDVarTable = "InstanceVars"}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBExecutePeriodically, Params = {TimeBetweenExecutions = 1, TrackTimeVar = "LastHeal", TrackTimeVarTable = "InstanceVars",
    ExecuteImmediately = false}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
      {Function = BBGetPAROrHealth, Params = {DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA}},
      {Function = BBMath, Params = {Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.005, DestVar = "Heal", MathOp = MO_MULTIPLY}},
      {Function = BBIncHealth, Params = {TargetVar = "Owner", Delta = 0, DeltaVar = "Heal", HealerVar = "Owner"}},
    }},
  }},
}
