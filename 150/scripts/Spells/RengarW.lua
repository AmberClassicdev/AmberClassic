-- Rengar, Battle Roar (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Effect5 + Coefficient * AP magic damage to enemies within CastRadius, and Effect3 armor and magic resist for 3 s (RengarWBuff). One
-- Ferocity when it hits an enemy. Empowered: he also heals 15 % of his maximum health. Reconstruction (a guide of October 2012): the 3 s,
-- the 15 % heal, and the cooldown of 15/14/13/12/11 s, which the 150 data leaves at 0.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 5, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", DataField = "CastRadius" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Hit", SrcValue = 0 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSetVarInTable, Params = { DestVar = "Hit", SrcValue = 1 } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Resist", DestVarTable = "NextBuffVars", Effect = 3, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarWBuff", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.15, DestVar = "Heal", MathOp = MO_MULTIPLY } },
    { Function = BBIncHealth, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Heal", HealerVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Hit", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 1, PARType = PAR_OTHER } },
    } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Cooldown", SrcValue = 16 } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Level", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_SUBTRACT } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MULTIPLY } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
}
