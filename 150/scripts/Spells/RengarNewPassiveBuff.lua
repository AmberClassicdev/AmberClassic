-- Rengar, Unseen Predator: "Rengar will leap to the target when using his next basic attack" (the 1.0.0.150 buff text of
-- RengarPassiveBuff, the name this stub carries). On him while he is in brush or stealthed and for its 0.5 s after (RengarNewPassive.lua).
-- Its effect is RengarPassiveBuff, which the stub preloads. NOT RETAIL: written for Amberline (150/scripts/README.md).
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  -- With five Ferocity the ring is RengarPassiveBuffEnhanced (also preloaded by the stub; choice: the stub does not say when it is used,
  -- full Ferocity is the only "enhanced" state of his kit). The ring follows Ferocity only at the buff's start.
  { Function = BBGetPAROrHealth, Params = { DestVar = "Ferocity", OwnerVar = "Owner", Function = GetPAR, PARType = PAR_OTHER } },
  { Function = BBIf, Params = { Src1Var = "Ferocity", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarPassiveBuffEnhanced.troy", Flags = 0, EffectIDVar = "Fx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarPassiveBuff.troy", Flags = 0, EffectIDVar = "Fx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
}
