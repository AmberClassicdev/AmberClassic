-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only; the 1.0.0.132 script is older).
-- Counter Strike as changed by 1.0.0.133 (Jax's patch history on the League of Legends wiki: dodge for 2 s instead of 1.5, 25% less area
-- damage, a second press after 1 s, new damage and 20% more per dodge; the 150 tooltip and the wiki of October 2012 say the same).
-- For 2 s Jax dodges every basic attack (the 1.0.0.132 script's dodge modifier, 100) and takes Effect3 (25)% less damage from area of
-- effect spells. Each dodge adds one to CharVars NumCounter. Pressing Counter Strike again after 1 s (the slot's cooldown is set to 1 s
-- on the first press, the second press costs nothing) or the end of the 2 s ends the stance: Jax strikes around him
-- (JaxCounterStrikeAttack, ExtraSpell4) and the full cooldown starts.
TargetExecuteBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "JaxCounterStrike", AttackerVar = "Owner" }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "ManaCost", Effect = 0, DataField = "ManaCost", DataFieldByLevel = true } },
    { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "ManaCost", PARType = PAR_MANA } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaxCounterStrike", ResetDuration = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell3", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "NumCounter", SrcValue = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaxCounterStrike", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 1, BroadcastEvent = false } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "NumCounter", SrcValue = 0 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatDodgeMod, TargetVar = "Owner", Delta = 100 } },
}
BuffOnDodgeBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "NumCounter", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "NumCounter" } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value1 = DAMAGESOURCE_SPELLAOE }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Reduction", Effect = 3, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Value = 100, Src2Var = "Reduction", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Kept" } },
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Kept", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "DamageAmount" } },
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "DamageAmount" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideCoolDownCheck = false, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  } },
}
