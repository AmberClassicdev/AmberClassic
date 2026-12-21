-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only; the 1.0.0.132 one is the old passive).
-- Ki Strike, the passive Shen keeps all game (CharScriptShen adds it). Sources: Shen's patch history on the League of Legends wiki (V1.0.0.134
-- "On-hit cooldown reduction changed to 1.5 seconds whenever attacking from 2 whenever being attacked", "Cooldown timer added"; V1.0.0.140b
-- "Cooldown increased to 9 seconds from 8"; V1.0.0.143 "Base damage reduced to 4 + (4 x level)"), Shen's wiki page of 5 November 2012 (rev.
-- 1450532: "every basic attack restores 1.5 seconds of cooldown", Feint: "Shen's basic attacks reduce the cooldown of Ki Strike by 3 seconds")
-- and the 150 tooltip (game_buff_tooltip_Shen_Passive_Marker: "Each time Shen attacks a minion or champion, Ki Strike's cooldown is reduced by
-- 1.5 seconds"; Feint: "his attacks reduce Ki Strike's cooldown by an additional @Effect5Amount@ seconds").
-- Ready: ShenWayOfTheNinjaAura (1.0.0.132 script: the next attack is ShenKiAttack). Spent: ShenWayOfTheNinjaCooldown, 9 s, started by
-- ShenKiAttack. An attack on a minion or champion (any AI unit but a turret) takes 1.5 s off it, Feint's Effect5 more while Feint holds. The Ki
-- Strike hit itself does not count (the timer starts on it).
-- What the client sees, from Riot's 1.0.0.150 server (the 150 replay with Shen, 83 Ki Strikes): ShenWayOfTheNinjaAura is a BUFF_Aura of 25000 s
-- while the strike is ready; ShenWayOfTheNinjaCooldown is a BUFF_CombatEnchancer of 25000 s added with 9 stacks, whose stack count is the seconds
-- left, rounded up, written on Shen's pass (9, 8 at 1.05 s, 7 at 2.09 s ... 1 at 8.19 s, over at 9.23 s without an attack; 9, 8 at 1.02 s, 7 at
-- 1.28 s after a hit, 6 at 1.55 s, 4 at 2.59 s after the next). CharVars KiReadyAt is the game time the strike comes back.
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaAura", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
}
BuffOnUpdateActionsBuildingBlocks = {
  -- Vorpal Blade's tooltip (the 150 client fills it from the script; Riot's 1.0.0.150 and 1.0.0.151 replays, Shen's own spellbook):
  -- @f2@ = Effect3 % of his maximum health, @f1@ = Effect2 + @f2@ (the heal ShenVorpalStar gives), @f3@ = a third of @f1@ (the kill's
  -- heal; Riot's series is 0.3331 of @f1@ in every sample, the script heals 0.33 of it). Without these writes the client shows +0.
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "QLevel" } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "QHealBase", SpellName = "ShenVorpalStar", Effect = 2, LevelVar = "QLevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "QHealPercent", SpellName = "ShenVorpalStar", Effect = 3, LevelVar = "QLevel" } },
    { Function = BBGetPAROrHealth, Params = { DestVar = "QMaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "QMaxHealth", Src2Var = "QHealPercent", Src1Value = 0, Src2Value = 0, DestVar = "QHealth", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "QHealth", Src1Value = 0, Src2Value = 0.01, DestVar = "QHealth", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "QHealth", Src2Var = "QHealBase", Src1Value = 0, Src2Value = 0, DestVar = "QHeal", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "QHeal", Src1Value = 0, Src2Value = 3, DestVar = "QKillHeal", MathOp = MO_DIVIDE } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QHeal", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QHealth", Index = 2, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QKillHeal", Index = 3, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
  -- Tooltip: @f1@ the level damage (4 + 4 x level), @f2@ the energy, @f3@ the bonus health part (10% of bonus health).
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 4, DestVar = "LevelDamage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "LevelDamage", Src1Value = 0, Src2Value = 4, DestVar = "LevelDamage", MathOp = MO_ADD } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "LevelDamage", Index = 1 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Energy", SrcValue = 10 } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Energy", SrcValue = 20 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 13, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Energy", SrcValue = 30 } },
  } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "Energy", Index = 2 } },
  { Function = BBGetStat, Params = { Stat = GetFlatHPPoolMod, TargetVar = "Owner", DestVar = "BonusHealth" } },
  { Function = BBMath, Params = { Src1Var = "BonusHealth", Src1Value = 0, Src2Value = 0.1, DestVar = "HealthDamage", MathOp = MO_MULTIPLY } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "HealthDamage", Index = 3 } },
  -- The cooldown: its stacks follow the seconds left.
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown" }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "KiNow" } },
    { Function = BBMath, Params = { Src1Var = "KiReadyAt", Src1VarTable = "CharVars", Src2Var = "KiNow", Src1Value = 0, Src2Value = 0, DestVar = "KiLeft", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "KiLeft", Src1Value = 0, Src2Value = 0, DestVar = "KiStacks", MathOp = MO_ROUNDUP } },
    { Function = BBIf, Params = { Src1Var = "KiStacks", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBGetBuffCountFromCaster, Params = { DestVar = "KiCount", TargetVar = "Owner", CasterVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown" } },
      { Function = BBMath, Params = { Src1Var = "KiCount", Src2Var = "KiStacks", Src1Value = 0, Src2Value = 0, DestVar = "KiSpent", MathOp = MO_SUBTRACT } },
      -- The block takes a constant count only (NumStacks): a pass takes 1 second and an attack or two at most.
      { Function = BBIf, Params = { Src1Var = "KiSpent", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 1 } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "KiSpent", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 2 } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "KiSpent", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 3 } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "KiSpent", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 4 } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "KiSpent", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 5 } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "KiSpent", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 6 } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "KiSpent", Value2 = 7, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown", NumStacks = 7 } },
      } },
    } },
  } },
  -- The cooldown is over: Ki Strike is ready again.
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown" }, SubBlocks = {
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "ShenWayOfTheNinjaAura" }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaAura", BuffAddType = BUFF_RENEW_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
  } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "ShenWayOfTheNinjaAura" }, SubBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "ShenWayOfTheNinjaCooldown" }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "KiStruckAt", Src2VarTable = "CharVars", Src1Value = 0, Src2Value = 0, DestVar = "Elapsed", MathOp = MO_SUBTRACT } },
    -- Not the Ki Strike hit itself (ShenKiAttack writes CharVars KiStruckAt when it starts the timer).
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.05, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Reduction", SrcValue = 1.5 } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "ShenFeint" }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "FeintLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "FeintExtra", SpellName = "ShenFeint", Effect = 5, LevelVar = "FeintLevel" } },
        { Function = BBMath, Params = { Src1Var = "Reduction", Src2Var = "FeintExtra", Src1Value = 0, Src2Value = 0, DestVar = "Reduction", MathOp = MO_ADD } },
      } },
      { Function = BBMath, Params = { Src1Var = "KiReadyAt", Src1VarTable = "CharVars", Src2Var = "Reduction", Src1Value = 0, Src2Value = 0, DestVar = "KiReadyAt",
        DestVarTable = "CharVars", MathOp = MO_SUBTRACT } },
    } },
  } },
  } },
  } },
  } },
  } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "shenwayoftheninjaaura" } },
  { Function = BBPreloadSpell, Params = { Name = "shenwayoftheninjacooldown" } },
}
