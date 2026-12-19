-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Rappel in the air (see EliseSpiderEInitial).
OnBuffActivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 2500, Flags = "AffectFriends AffectMinions NotAffectSelf ", IteratorVar = "Pet" }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Pet", BuffName = "EliseSpiderling", AttackerVar = "Owner" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Pet", AttackerVar = "Owner", BuffName = "EliseSpiderESpiderling", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 3, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1 } },
    } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "ELevel" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "ELevel", SrcVar = "ELevel" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_indicator.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "EliseSpiderEDescent" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RappelSet", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "EliseSpiderEInitial" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ELevel", SrcVar = "ELevel", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "EliseSpiderEInitial", LevelVar = "ELevel" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
  { Function = BBIf, Params = { Src1Var = "RappelSet", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "RappelTarget", SrcVarTable = "CharVars" } },
    { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Prey", DestVar = "Gap" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Reach", Effect = 0, DataField = "CastRange", SpellName = "EliseSpiderEDescent" } },
      { Function = BBIf, Params = { Src1Var = "Gap", Src2Var = "Reach", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBGetUnitPosition, Params = { UnitVar = "Prey", PositionVar = "LandPos" } },
        { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "LandPos" } },
      } },
    } },
  } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 0 } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_E_land.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
}
