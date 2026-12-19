-- Nautilus, Staggering Blow (see CharScriptNautilus.lua). NOT RETAIL: written for Amberline.
-- The blow deals 2 + 6 x Nautilus's level bonus physical damage and roots for 0.5 / 0.75 / 1 s from levels 1 / 7 / 13 (LoL Wikia,
-- Nautilus, rev 1443242 of 2012-11-02, text unchanged since rev 607995 of 2012-02-15; the 1.0.0.150 tooltip has the damage, @f1@, and the
-- root, @f2@; V3.14 patch notes give the same earlier root). Once per target every 12 s (V1.0.0.134 notes). Towers are not rooted.
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Owner", BuffName = "NautilusPassiveCheck" }, SubBlocks = {
          { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "HeroLevel" } },
          { Function = BBSetVarInTable, Params = { DestVar = "Root", SrcValue = 0.5 } },
          { Function = BBIf, Params = { Src1Var = "HeroLevel", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Root", SrcValue = 0.75 } },
          } },
          { Function = BBIf, Params = { Src1Var = "HeroLevel", Value2 = 13, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Root", SrcValue = 1 } },
          } },
          { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 6, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
          { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 2, DestVar = "Bonus", MathOp = MO_ADD } },
          { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
              DamageVar = "Bonus", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0,
              PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusPassiveRoot",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Snare, MaxStack = 1, NumberOfStacks = 1,
              Duration = 0, DurationVar = "Root", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true,
              IsHiddenOnClient = false } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusPassiveCheck",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
              Duration = 12, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
    } },
  } },
}
