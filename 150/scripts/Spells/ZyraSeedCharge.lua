-- Zyra, Rampant Growth: the charges and the passive cooldown reduction, on Zyra (see ZyraSeed.lua). NOT RETAIL: written for Amberline.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Reduction", SpellName = "ZyraSeed", Effect = 2, LevelVar = "WLevel" } },
    { Function = BBMath, Params = { Src1Var = "Reduction", Src1Value = 0, Src2Value = -0.01, DestVar = "Reduction", MathOp = MO_MULTIPLY } },
    { Function = BBIncStat, Params = { Stat = IncPercentCooldownMod, TargetVar = "Owner", DeltaVar = "Reduction", Delta = 0 } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "SeedCharges", Src1VarTable = "CharVars", Value2 = 2, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "SeedNext", Src2VarTable = "CharVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "SeedCharges", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "SeedCharges",
          DestVarTable = "CharVars", MathOp = MO_ADD } },
      { Function = BBIf, Params = { Src1Var = "SeedCharges", Src1VarTable = "CharVars", Value2 = 2, CompareOp = CO_LESS_THAN }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
            OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Recharge", SpellName = "ZyraSeed", Effect = 1, LevelVar = "WLevel" } },
        { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
        { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
        { Function = BBMath, Params = { Src1Var = "Recharge", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Recharge",
            MathOp = MO_MULTIPLY } },
        { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Recharge", Src1Value = 0, Src2Value = 0, DestVar = "SeedNext",
            DestVarTable = "CharVars", MathOp = MO_ADD } },
      } },
    } },
  } },
}
