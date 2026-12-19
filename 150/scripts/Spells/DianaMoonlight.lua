-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonlight: Crescent Strike lit the unit. Diana's team sees it for as long ("revealing them", the 150 tooltip; not through stealth:
-- "Diana has vision of you") and Lunar Rush on it has no cooldown (DianaTeleportMarker).
-- The mark is the effect pair the 150 script preloads: diana_q_moonlight.troy and diana_q_moonlight_self.troy on a unit, the _champ
-- pair on a champion, the _valkyrie names for Dark Valkyrie Diana (skin 1). Reconstruction: the _self effect is shown to Diana alone and
-- the other to everyone (the RiotZed 4.17 kit creates both on each lit unit; who was sent which is not known); the vision is a bubble
-- of radius 50 on the unit, as the 1.0.0.132 script JarvanIVCataclysmVisibility reveals one.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "DianaSkin" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBAddUnitPerceptionBubble, Params = { TeamVar = "TeamID", Radius = 50, TargetVar = "Owner", Duration = 25000, SpecificUnitsClientOnlyVar = "Nothing", RevealSpecificUnitOnlyVar = "Nothing", RevealSteath = false, BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_champ_valkyrie.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_champ_self_valkyrie.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = true, SpecificUnitOnlyVar = "Attacker", EffectIDVar = "MarkSelf", EffectIDVarTable = "InstanceVars" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_champ.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_champ_self.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = true, SpecificUnitOnlyVar = "Attacker", EffectIDVar = "MarkSelf", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_valkyrie.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_self_valkyrie.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = true, SpecificUnitOnlyVar = "Attacker", EffectIDVar = "MarkSelf", EffectIDVarTable = "InstanceVars" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_moonlight_self.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = true, SpecificUnitOnlyVar = "Attacker", EffectIDVar = "MarkSelf", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "MarkSelf", EffectIDVarTable = "InstanceVars" } },
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
