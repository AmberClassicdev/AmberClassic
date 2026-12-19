-- Varus, Chain of Corruption: a tether on its way to a champion near the rooted one (see VarusR.lua). NOT RETAIL: written for Amberline.
-- When it ends, the champion is struck if it is still within reach of the champion it came from and was not struck yet.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Source", RequiredVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Attacker", BuffName = "VarusRHit" }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Source", SrcVar = "Source", SrcVarTable = "InstanceVars" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 600 } },
      { Function = BBDistanceBetweenObjects, Params = { DestVar = "Distance", ObjectVar1 = "Owner", ObjectVar2 = "Source" } },
      { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Reach", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Target", SrcVar = "Owner" } },
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
              OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "VarusR", Effect = 1, LevelVar = "RLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "VarusR", DataField = "Coefficient" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusRHit", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars", TickRate = 0,
            CanMitigateDuration = false, IsHiddenOnClient = true } },
        { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
            DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
            SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusRRoot", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Snare, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0,
            CanMitigateDuration = false, IsHiddenOnClient = false } },
        { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Blight", TargetVar = "Target", CasterVar = "Attacker", BuffName = "VarusWDebuff" } },
        { Function = BBIf, Params = { Src1Var = "Blight", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
          { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
                OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
          { Function = BBGetSpellEffect, Params = { DestVar = "PerStack", SpellName = "VarusW", Effect = 2, LevelVar = "WLevel" } },
          { Function = BBGetSpellCoefficient, Params = { DestVar = "PerStackAP", Coefficient = 2, SpellName = "VarusW" } },
          { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Attacker", DestVar = "AP" } },
          { Function = BBMath, Params = { Src1Var = "AP", Src1Value = 0, Src2Var = "PerStackAP", Src2Value = 0, DestVar = "PerStackAP", MathOp = MO_MULTIPLY } },
          { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Var = "PerStackAP", Src2Value = 0, DestVar = "PerStack", MathOp = MO_ADD } },
          { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Var = "Blight", Src2Value = 0, DestVar = "Percent", MathOp = MO_MULTIPLY } },
          { Function = BBGetPAROrHealth, Params = { DestVar = "TargetMaxHealth", OwnerVar = "Target", Function = GetMaxHealth, PARType = PAR_MANA } },
          { Function = BBMath, Params = { Src1Var = "TargetMaxHealth", Src1Value = 0, Src2Var = "Percent", Src2Value = 0, DestVar = "BlightDamage", MathOp = MO_MULTIPLY } },
          { Function = BBMath, Params = { Src1Var = "BlightDamage", Src1Value = 0, Src2Value = 0.01, DestVar = "BlightDamage", MathOp = MO_MULTIPLY } },
          { Function = BBGetTeamID, Params = { TargetVar = "Target", DestVar = "TargetTeam" } },
          { Function = BBIf, Params = { Src1Var = "TargetTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBMath, Params = { Src1Var = "BlightDamage", Src1Value = 0, Src2Value = 360, DestVar = "BlightDamage", MathOp = MO_MIN } },
          } },
          { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusWDebuff", NumStacks = 10 } },
          { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
              DamageVar = "BlightDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0,
              PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "VarusRSpread", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0.25,
            CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
}
