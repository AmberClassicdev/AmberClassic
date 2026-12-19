-- Lulu, Glitterlance: Pix's lance (see LuluQ.lua and LuluQMissile.lua, the same hit). NOT RETAIL: written for Amberline.
-- An enemy struck by the other lance of the same cast (LuluQHit, 1 s: the cooldown is longer) takes nothing more.
BuffName = nil
AutoBuffActivateEffect = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "LuluQHit" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "LuluQHit",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "LuluQ", Effect = 1, LevelVar = "QLevel" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "LuluQ", DataField = "Coefficient" } },
      { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
          DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
          SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "LuluQ", Effect = 2, LevelVar = "QLevel" } },
      { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "Slow", DestVarTable = "NextBuffVars",
          MathOp = MO_MULTIPLY } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Duration", SpellName = "LuluQ", Effect = 3, LevelVar = "QLevel" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Duration", DestVarTable = "NextBuffVars", SrcVar = "Duration" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "LuluQSlow",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
          DurationVar = "Duration", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
    } },
  } },
}
