-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this buff with its name, texture and effect only: "Shen Destabilize",
-- archersmark_tar.troy). Vorpal Blade's mark: an allied champion of Shen that damages the marked unit, by attack or spell, gets
-- ShenVorpalStarHeal (the 1.0.0.132 heal over time, LifeTapMod each second, three ticks), which a later hit renews (Shen's wiki page of 5 November
-- 2012: "with the duration refreshing upon subsequent damage"). Shen's own blade lands before the mark, so it does not trigger it.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "LifeTapMod", RequiredVarTable = "InstanceVars" } },
}
BuffOnTakeDamageBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Shen" } },
  { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Shen", CompareOp = CO_SAME_TEAM }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "LifeTapMod", DestVarTable = "NextBuffVars", SrcVar = "LifeTapMod", SrcVarTable = "InstanceVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Shen", BuffName = "ShenVorpalStarHeal", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Heal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.9, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "shenvorpalstarheal" } },
}
