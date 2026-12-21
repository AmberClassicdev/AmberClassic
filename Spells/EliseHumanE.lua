-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Cocoon: the line missile (the slot spell itself, CastType 3, 1300 speed, 70 wide) stops at the first enemy and stuns it 1.5 s (the
-- tooltip's figure: the 150 record's effects are Rappel's). A hit readies a spiderling.
-- The stun is a buff of its own name: Riot's 1.0.0.150/151 server put EliseHumanE (type Stun, 1.5 s, shorter under Tenacity: 1.35, 0.97)
-- on the unit hit and never the global Stun (104 BuffAdd2 cast by Elise in the LoLReplay replays, no Stun among her casts), with the
-- two Elise_human_E_tar effects and no Stun_glb. Riot killed those two when the stun ended (55 of 56 casts, 0.53-1.75 s after them),
-- so the buff makes them and its end removes them. The buff below does what the shipped Stun.luaobj does (SetStunned, assist marker).
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "EliseHumanE", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Stun, Duration = 1.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = true, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
    { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "MaxBrood", Effect = 5, SpellName = "EliseR", LevelVar = "RLevel" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderlingsReady", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 0, MaxStackVar = "MaxBrood", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetStunned, TargetVar = "Owner", SrcValue = true } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_E_tar.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "TarFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_E_tar2.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Tar2Fx", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetStunned, TargetVar = "Owner", SrcValue = true } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "TarFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Tar2Fx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetStunned, TargetVar = "Owner", SrcValue = false } },
}
