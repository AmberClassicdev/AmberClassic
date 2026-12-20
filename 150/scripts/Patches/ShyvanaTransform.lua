-- NOT RETAIL. ShyvanaTransform (1.0.0.132 script: Dragon's Descent, the dragon form) with the fire Riot's 1.0.0.150 server puts on the dragon.
-- The 150 stub of this buff preloads shyvana_shadow_dragon_idle.troy (the 132 file has no such effect); Riot's 1.0.0.151 traffic (replays, 33
-- transforms at skin 0; 151 changed nothing of Shyvana) sends it nine times as the form starts, bound to Shyvana on the bones l_forearm,
-- R_ForeArm, chest, R_shoulder, l_shoulder, Tail_a, R_hand, l_hand and hip of the dragon (bone hashes of the packets, matched against
-- ShyvanaDragon's skeletons), and kills them when the form ends. The bone list is Riot's; that the same nine go out for every skin is not seen
-- (one replay with another skin).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "l_forearm", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle1", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_ForeArm", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle2", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "chest", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle3", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_shoulder", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle4", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "l_shoulder", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle5", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "Tail_a", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle6", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "R_hand", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle7", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "l_hand", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle8", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "hip", EffectName = "shyvana_shadow_dragon_idle.troy", Flags = 0,
      EffectIDVar = "Idle9", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle1", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle2", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle3", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle4", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle5", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle6", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle7", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle8", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle9", EffectIDVarTable = "InstanceVars" } },
  } },
}
