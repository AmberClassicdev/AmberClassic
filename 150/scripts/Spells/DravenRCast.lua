-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Whirling Death: Draven hurls his axes across the map (DravenR, ExtraSpell2, a bouncing line missile). While they fly the R slot is
-- toggled (DravenRDoublecast, SpellToggleSlot 4): casting it again makes the axes turn back now. The cooldown (Cooldown1-3, read at run
-- time, with cooldown reduction) starts when the axes turn, counted from the cast, as the RiotZed 4.17 kit does.
SelfExecuteBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "DravenRDoublecast", AttackerVar = "Owner" }, SubBlocks = {
    { Function = BBTurnLineMissile, Params = { MissileIDVarTable = "CharVars", MissileIDVar = "RMissile", MissileID = 0 } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenRDoublecast", ResetDuration = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "RCastTime" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RCastTime", SrcVar = "RCastTime" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RHits", SrcValue = 0 } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RMissile", SrcValue = 0 } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
    { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
    { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
    { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "RDamage" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Floor", Effect = 2 } },
    { Function = BBMath, Params = { Src1Var = "Floor", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "CharVars", DestVar = "RFloor" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RTurned", SrcValue = false } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0.5, BroadcastEvent = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenRDoublecast", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 40, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos", OverrideCastPosition = false, SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  } },
}
