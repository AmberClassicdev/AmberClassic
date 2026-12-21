-- NOT RETAIL. XenZhaoSweep (1.0.0.132 script: Audacious Charge) with the 1.0.0.143-148 changes (notes of patch 1.0.0.143; Xin Zhao's patch
-- history on the League of Legends wiki: V1.0.0.143 "Slow increased to 25 / 30 / 35 / 40 / 45% from 20 / 25 / 30 / 35 / 40%", V1.0.0.144
-- "Base damage reduced to 70 / 110 / 150 / 190 / 230"; his wiki page of October 2012: "(+ 60% AP)", slow "for 2 seconds", the charge
-- "challenges an enemy"; 150 tooltip game_spell_tooltip_XenZhaoSweep). Damage (Effect1), ability power ratio (Coefficient), slow (Effect2) and
-- its duration (Effect4) are read from the player's 150 data; the charge's target is challenged on arrival (XenZhaoIntimidate, as an attack does).
-- The slow already ignores tenacity in the 1.0.0.132 script (CanMitigateDuration false; V1.0.0.148 fixed "Slow being reduced by Tenacity").
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "DamageDealt", DestVarTable = "NextBuffVars" },
    Before = { { Function = BBGetSpellEffect, Params = { DestVar = "SweepDamage", Effect = 1 } } },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "DamageDealt", DestVarTable = "NextBuffVars", SrcVar = "SweepDamage" } } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars" },
    Before = { { Function = BBGetSpellEffect, Params = { DestVar = "SlowPercent", Effect = 2, SpellName = "XenZhaoSweep", LevelVar = "Level" } } },
    Block = { Function = BBMath, Params = { Src1Var = "SlowPercent", Src1Value = 0, Src2Value = -0.01, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
      MathOp = MO_MULTIPLY } } },
  -- The order of Riot's server (replays of 1.0.0.151/152, 422 charges): the challenge, the slow, then the damage. A unit the charge kills has
  -- both ended with its death (13 of 13, their effect never drawn); added after the damage they stood on the corpse for their 2 and 3 seconds.
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBApplyDamage", Where = { SpellDamageRatio = 0.4 }, Blocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "SlowDuration", Effect = 4, SpellName = "XenZhaoSweep", LevelVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "Slow", BuffAddType = BUFF_STACKS_AND_OVERLAPS,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 100, NumberOfStacks = 1, Duration = 0, DurationVar = "SlowDuration",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    { Function = BBGetSpellCoefficient, Params = { DestVar = "SweepRatio", SpellName = "XenZhaoSweep" } },
    { Function = "Matched", Set = { SpellDamageRatio = 0, SpellDamageRatioVar = "SweepRatio" } },
  } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Slow", Duration = 1.5 }, Blocks = {} },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBGetSlotSpellInfo", Before = {
    { Function = BBIf, Params = { Src1Var = "Caster", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Caster", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Caster", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
          -- One challenged unit at a time: the last one's challenge ends. BUFF_Shred: Riot's BuffAdd2 of XenZhaoIntimidate carries type 27, 3 s, not
            -- hidden (150/151 replays, 1 623 adds); a new hit on the challenged unit renews it (removal 3 s after the last hit).
          { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000,
            Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Challenged", BuffNameFilter = "XenZhaoIntimidate",
            InclusiveBuffFilter = true }, SubBlocks = {
            { Function = BBIf, Params = { Src1Var = "Challenged", Src2Var = "Caster", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
              { Function = BBSpellBuffRemove, Params = { TargetVar = "Challenged", AttackerVar = "Owner", BuffName = "XenZhaoIntimidate" } },
            } },
          } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Caster", AttackerVar = "Owner", BuffName = "XenZhaoIntimidate", BuffAddType = BUFF_RENEW_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Shred, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
            TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
    } },
  } },
}
