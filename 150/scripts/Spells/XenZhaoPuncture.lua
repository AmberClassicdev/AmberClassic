-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this buff with its name, icon and PreLoad only; it preloads
-- XenZhaoIntimidate). Challenge, Xin Zhao's innate since the 1.0.0.143 rework (CharScriptXinZhao adds this buff for the whole game): a basic attack
-- that lands challenges its target, XenZhaoIntimidate for 3 seconds (armor -15%). "Only one target can be challenged at a given time" (150
-- tooltip game_buff_tooltip_XenZhaoPuncture): a new challenge ends the last one. The 1.0.0.132 file healed on every third attack; 1.0.0.143
-- moved that heal to Battle Cry's passive (XenZhaoBattleCryPassive.lua).
-- Sources: the 150 tooltips (fontconfig_en_US 0.0.0.112), Xin Zhao's patch history on the League of Legends wiki (V1.0.0.143 rework, V1.0.0.144,
-- V1.0.0.148), the notes of patch 1.0.0.143 and Xin Zhao's wiki page of October 2012 (the last revision before 1.0.0.151).
-- Choice: turrets and allies are not challenged (the text names "his target"; which units it may take is not documented).
BuffTextureName = "XinZhao_TirelessWarrior.dds"
BuffName = "XenZhaoPuncture"
PersistsThroughDeath = true
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
            -- One challenged unit at a time: the last one's challenge ends. BUFF_Shred: Riot's BuffAdd2 of XenZhaoIntimidate carries type 27, 3 s, not
            -- hidden (150/151 replays, 1 623 adds); a new hit on the challenged unit renews it (removal 3 s after the last hit).
            { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000,
              Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Challenged", BuffNameFilter = "XenZhaoIntimidate",
              InclusiveBuffFilter = true }, SubBlocks = {
              { Function = BBIf, Params = { Src1Var = "Challenged", Src2Var = "Target", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
                { Function = BBSpellBuffRemove, Params = { TargetVar = "Challenged", AttackerVar = "Owner", BuffName = "XenZhaoIntimidate" } },
              } },
            } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "XenZhaoIntimidate", BuffAddType = BUFF_RENEW_EXISTING,
              StacksExclusive = true, BuffType = BUFF_Shred, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
              TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
          } },
        } },
      } },
    } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "xenzhaointimidate" } },
}
