-- NOT RETAIL. Isolated-target mark of Taste Their Fear (1.0.0.150). KhazixPassive.lua adds it, with Kha'Zix as caster, on each enemy
-- champion or minion near him that KhazixQ would call isolated (no other unit of its team within 350), and renews it while that holds.
-- The 150 file of this buff only preloads particles (khazix_q_alone_buf, _buf_minion, _ring, _fear, _fear_self) and has no code. This file
-- draws khazix_q_alone_buf.troy on a champion and khazix_q_alone_buf_minion.troy on a minion, for Kha'Zix's client only: the roles are read
-- from the particle names, not from a source. The ring and the two fear particles are not used, since no source says when they play.
OnBuffActivateBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_q_alone_buf.troy", Flags = 0, EffectIDVar = "Mark",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_q_alone_buf_minion.troy", Flags = 0, EffectIDVar = "Mark",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars"}},
}
