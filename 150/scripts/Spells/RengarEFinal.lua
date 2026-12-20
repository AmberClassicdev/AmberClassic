-- Rengar, Bola Strike: the bola reaching its target (see RengarE.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- 1.0.0.150 tooltip: Effect1 + Coefficient * bonus attack damage physical damage and a slow of Effect3 %, "Enemy Movement Speed recovers
-- over 2.5 seconds" (RengarESlow). One Ferocity on the hit. The figures are RengarE's, the spell the tooltip describes.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "RengarE", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "RengarE", DataField = "Coefficient" } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Attacker", DestVar = "Total" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
      DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "RengarE", Effect = 3, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "Slow", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  { Function = BBSetVarInTable, Params = { DestVar = "Duration", DestVarTable = "NextBuffVars", SrcValue = 2.5 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "RengarESlow", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  { Function = BBIncPAR, Params = { TargetVar = "Attacker", Delta = 1, PARType = PAR_OTHER } },
}
