-- Ziggs, Hexplosive Minefield: one small mine's flight; where it lands the mine opens (see ZiggsE.lua). NOT RETAIL: written for Amberline.
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "Spot" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_mis_mineopen_pool.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Spot", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_mis_mineopen.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Spot", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "ZiggsE", Effect = 3 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ZiggsEMine",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
