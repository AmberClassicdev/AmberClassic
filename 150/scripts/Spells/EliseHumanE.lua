-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Cocoon: the line missile (the slot spell itself, CastType 3, 1300 speed, 70 wide) stops at the first enemy and stuns it 1.5 s (the
-- tooltip's figure: the 150 record's effects are Rappel's). A hit readies a spiderling.
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBApplyStun, Params = { AttackerVar = "Owner", TargetVar = "Target", Duration = 1.5 } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_E_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_E_tar2.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
    { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "MaxBrood", Effect = 5, SpellName = "EliseR", LevelVar = "RLevel" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderlingsReady", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 0, MaxStackVar = "MaxBrood", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
  } },
}
