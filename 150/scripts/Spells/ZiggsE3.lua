-- Ziggs, Hexplosive Minefield: one small mine's flight; where it lands the mine opens (see ZiggsE.lua). NOT RETAIL: written for Amberline.
TargetExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "Spot" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_mis_mineopen.troy", Flags = 0,
      EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "Spot", SpecificUnitOnlyVar = "Nothing",
      SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "ZiggsE", Effect = 3 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ZiggsEMine",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
