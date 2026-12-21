-- NOT RETAIL. Isolated-target mark of Taste Their Fear (1.0.0.150). KhazixPassive.lua adds it, with Kha'Zix as caster, on each enemy
-- champion or minion near him that KhazixQ would call isolated (no other unit of its team within 350), and renews it while that holds.
-- The 150 file of this buff only preloads particles (khazix_q_alone_buf, _buf_minion, _ring, _fear, _fear_self) and has no code. This file
-- draws khazix_q_alone_buf.troy on a champion and khazix_q_alone_buf_minion.troy on a minion, for Kha'Zix's client only: the roles are read
-- from the particle names, not from a source. An isolated champion's own client also gets khazix_q_alone_fear_self.troy (its texture is
-- an isolation warning) bound to Kha'Zix: Riot's later server sent the isolated champion alone a warning bound to Kha'Zix (RiotZed,
-- kit.khazix.isolation-pov-416, one 4.16 recording); that the 150 server did the same with this particle is this file's reading.
-- Riot's 1.0.0.151 traffic (one replay that shows them, 2012) draws Khazix_Q_Alone_ring.troy with Khazix_Q_Alone_buf.troy, in the same
-- packet, bound to the isolated champion, and _buf_minion alone on a minion; so the ring goes with the champion's mark here.
-- khazix_q_alone_fear.troy is not used, since no source says when it plays; Riot's spectator traffic never shows _fear_self.
OnBuffActivateBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_q_alone_buf.troy", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", TargetBoneName = "weapon_b1", Flags = 0, EffectIDVar = "Mark",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_q_alone_ring.troy", Flags = 0, EffectIDVar = "Ring",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Attacker", EffectName = "khazix_q_alone_fear_self.troy", Flags = 0, EffectIDVar = "Warning",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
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
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Ring", EffectIDVarTable = "InstanceVars"}},
    {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Warning", EffectIDVarTable = "InstanceVars"}},
  }},
}
