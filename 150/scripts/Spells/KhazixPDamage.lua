-- NOT RETAIL. Unseen Threat ready (1.0.0.150), on Kha'Zix until his next basic attack on an enemy champion spends it (KhazixPassive.lua).
-- The globals are the 150 file's. While it lasts his hands glow and his attacks play Attack1_Passive (a clip of the 150 animation file;
-- the RiotZed public source's 4.17 notes have the same override of both attack clips and the glow on the two hand buff bones). The 150
-- file preloads four pairs of glows; which pair shows follows their names: _evo with Enlarged Claws evolved, _r with Active Camouflage
-- evolved, _evor with both.
OnBuffActivateBuildingBlocks = {
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 0, DestVar = "Claws"}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Camouflage"}},
  {Function = BBIf, Params = {Src1Var = "Claws", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Camouflage", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_l_evor.troy", Flags = 0, EffectIDVar = "Left", EffectIDVarTable = "InstanceVars", BoneName = "L_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_r_evor.troy", Flags = 0, EffectIDVar = "Right", EffectIDVarTable = "InstanceVars", BoneName = "R_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_l_evo.troy", Flags = 0, EffectIDVar = "Left", EffectIDVarTable = "InstanceVars", BoneName = "L_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_r_evo.troy", Flags = 0, EffectIDVar = "Right", EffectIDVarTable = "InstanceVars", BoneName = "R_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Camouflage", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_l_r.troy", Flags = 0, EffectIDVar = "Left", EffectIDVarTable = "InstanceVars", BoneName = "L_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_r_r.troy", Flags = 0, EffectIDVar = "Right", EffectIDVarTable = "InstanceVars", BoneName = "R_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_l.troy", Flags = 0, EffectIDVar = "Left", EffectIDVarTable = "InstanceVars", BoneName = "L_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_p_damage_buf_r.troy", Flags = 0, EffectIDVar = "Right", EffectIDVarTable = "InstanceVars", BoneName = "R_BUFFBONE_GLB_HAND_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
  }},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_Passive", OwnerVar = "Owner"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Attack2", OverrideAnim = "Attack1_Passive", OwnerVar = "Owner"}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Left", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Right", EffectIDVarTable = "InstanceVars"}},
  {Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Attack1", OwnerVar = "Owner"}},
  {Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Attack2", OwnerVar = "Owner"}},
}
