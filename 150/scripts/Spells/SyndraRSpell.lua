-- Syndra, Unleashed Power: the spheres reaching their target (see SyndraR.lua). NOT RETAIL: written for Amberline.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraR", Effect = 1, LevelVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraR", DataField = "Coefficient" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Left", SrcVar = "Count", SrcVarTable = "InstanceVars" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Owner" } },
  { Function = BBWhile, Params = { Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 1, DestVar = "Left", MathOp = MO_SUBTRACT } },
  } },
}
