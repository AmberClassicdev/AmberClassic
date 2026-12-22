-- Varus, Blight: a stack on a unit (see VarusW.lua). NOT RETAIL: written for Amberline (150/scripts/README.md). The buff counts; the
-- detonation is VarusWDetonate. Each stack shows the counter of its number, VarusW_counter_01, 02 or 03, on the bone "root" (the
-- effects and the bone the 1.0.0.150 stub names), and takes it away when it ends.
-- One counter at a time: Riot's server removes the counter of the stack before at the very moment it creates the next (replays 1.0.0.151 and 152),
-- so the ids are kept on the unit, not on the stack.
-- Riot's server sends the counter once per stack: 01 once, 02 twice and 03 three times, in one frame on the same bone, and removes every copy
-- together (1.0.0.150/151 replays: 163 of 163 and 69 of 69 units).
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "VarusWCounter", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "VarusWCounter2", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "VarusWCounter3", EffectIDVarTable = "CharVars" } },
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Owner", CasterVar = "Attacker", BuffName = "VarusWDebuff" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusW_counter_01.troy", Flags = 0, EffectIDVar = "VarusWCounter", EffectIDVarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusW_counter_02.troy", Flags = 0, EffectIDVar = "VarusWCounter", EffectIDVarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusW_counter_02.troy", Flags = 0, EffectIDVar = "VarusWCounter2", EffectIDVarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusW_counter_03.troy", Flags = 0, EffectIDVar = "VarusWCounter", EffectIDVarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusW_counter_03.troy", Flags = 0, EffectIDVar = "VarusWCounter2", EffectIDVarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusW_counter_03.troy", Flags = 0, EffectIDVar = "VarusWCounter3", EffectIDVarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "VarusWCounter", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "VarusWCounter2", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "VarusWCounter3", EffectIDVarTable = "CharVars" } },
}
