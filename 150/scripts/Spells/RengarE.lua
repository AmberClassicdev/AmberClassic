-- Rengar, Bola Strike (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A bola at an enemy: Effect1 + Coefficient * his bonus attack damage physical damage (1.0.0.150 tooltip: CharBonusPhysical) and a slow of Effect3 % fading over 2.5 s
-- (RengarESlow). One Ferocity on the hit. Empowered: a root of Effect5 seconds first (RengarERoot), then the slow over the rest.
-- Reconstruction (a guide of October 2012): the 2.5 s and the fading; the bolas flies as RengarE's own missile.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "RengarE", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "RengarE", DataField = "Coefficient" } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Attacker", DestVar = "Total" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
      DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "RengarE", Effect = 3, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "Slow", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  { Function = BBSetVarInTable, Params = { DestVar = "Duration", DestVarTable = "NextBuffVars", SrcValue = 2.5 } },
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Root", SpellName = "RengarE", Effect = 5, LevelVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "RengarERoot", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Snare, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Root",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIncPAR, Params = { TargetVar = "Attacker", Delta = 1, PARType = PAR_OTHER } },
  } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "RengarESlow", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
}
