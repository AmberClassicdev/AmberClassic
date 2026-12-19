-- Nautilus, Dredge Line: the anchor's flight (see NautilusAnchorDrag.lua). NOT RETAIL: written for Amberline.
-- The release's stub carries Blitzcrank's leftovers (BuffName LeblancShackleBeam, AutoCooldownByLevel); they are cleared here.
BuffName = nil
AutoCooldownByLevel = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "AnchorHit", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "AnchorHit", DestVarTable = "CharVars", SrcValue = 1 } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "NautilusAnchorDrag", Effect = 1 } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusAnchorDrag", DataField = "Coefficient" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Target", ObjectVar2 = "Attacker" } },
    { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 0.5, DestVar = "Half", MathOp = MO_MULTIPLY } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Attacker", LocationVar = "TargetPos" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Attacker", Distance = 0, DistanceVar = "Half", OffsetAngle = 0,
        PositionVar = "Destination", PositionVarTable = "NextBuffVars" } },
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "NautilusAnchorDragRoot",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "NautilusAnchorDrag",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
-- The release's data gives this line a range of 25000 (the anchor's reach is CastRangeDisplayOverride); the line is ended here where
-- NautilusAnchorDrag aimed it (CharVars.AnchorStart, AnchorLength), at the wall or at full reach.
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "AnchorHit", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBDistanceBetweenPoints, Params = { DestVar = "Flown", Point1Var = "MissilePosition", Point2Var = "AnchorStart",
        Point2VarTable = "CharVars" } },
    { Function = BBIf, Params = { Src1Var = "Flown", Src2Var = "AnchorLength", Src2VarTable = "CharVars", CompareOp = CO_GREATER_THAN_OR_EQUAL },
      SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "AnchorHit", DestVarTable = "CharVars", SrcValue = 1 } },
      { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
    { Function = BBIf, Params = { Src1Var = "AnchorWall", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Destination", DestVarTable = "NextBuffVars", SrcVar = "AnchorEnd",
          SrcVarTable = "CharVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusAnchorDrag",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
          Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION,
          SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", SpellName = "NautilusAnchorDrag", DataField = "Cooldown",
          DataFieldByLevel = true, LevelVar = "Level" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Refund", SpellName = "NautilusAnchorDrag", Effect = 3, LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "Refund", Src1Value = 0, Src2Value = 0.01, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Value = 1, Src2Var = "Refund", Src2Value = 0, DestVar = "Keep", MathOp = MO_SUBTRACT } },
      { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
      { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
      { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown",
          MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Keep", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown",
          MathOp = MO_MULTIPLY } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 0, SlotType = SpellSlots,
          SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    } },
  } },
  } },
}
