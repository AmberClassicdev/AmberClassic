-- Varus, Hail of Arrows: one of the arrows drawn around the volley (see VarusE.lua). NOT RETAIL: written for Amberline
-- (150/scripts/README.md). It hits nothing. Where it lands the 1.0.0.150 stub names VarusEAOEMini, and VarusEAOEMini_amber, taken here
-- for Blight Crystal Varus (skin 1, the only other skin of the 1.0.0.150 character file. Choice: nothing names the skin of "_amber").
-- The arrow stays as long as the volley's ground: Riot's server removed it 4.1 s after it landed (4 896 of 4 898 in the 1.0.0.151 and 152
-- replays), so it is held by a buff of this script's own name on its marker.
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", SpellName = "VarusE", Effect = 3, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "VarusEMissileDummy4", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration", BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "VarusSkin" } },
  { Function = BBIf, Params = { Src1Var = "VarusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "VarusEAOEMini_amber.troy", Flags = 0, EffectIDVar = "Arrow",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "VarusEAOEMini.troy", Flags = 0, EffectIDVar = "Arrow",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Arrow", EffectIDVarTable = "InstanceVars" } },
}
