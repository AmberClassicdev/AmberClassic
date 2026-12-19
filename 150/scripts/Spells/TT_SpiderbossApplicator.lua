-- NOT RETAIL. Vilemaw's reward (1.0.0.150, the new Twisted Treeline): the buff Vilemaw carries from its spawn (CharScriptTT_Spiderboss)
-- whose death hands Crest of Crushing Wrath (TT_BossBuff, the buff this stub preloads) to every living champion of the killer's team for
-- 120 seconds: "Once defeated, Vilemaw will grant all living members of the killing team the Crest of Crushing Wrath" (LoL wiki, page
-- Vilemaw, revision of 8 November 2012); duration 2:00 (page Crest of Crushing Wrath, 4 November 2012). Written as the Baron's 1.0.0.132
-- ResistantSkin BuffOnDeath writes Exalted with Baron Nashor.
PersistsThroughDeath = true
NonDispellable = true
BuffOnDeathBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "TeamID", Value2 = TEAM_ORDER, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBForEachChampion, Params = { IteratorVar = "Unit", Team = TEAM_ORDER, InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Unit", BuffName = "TT_BossBuff", BuffAddType = BUFF_RENEW_EXISTING,
          StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 120, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "TeamID", Value2 = TEAM_CHAOS, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBForEachChampion, Params = { IteratorVar = "Unit", Team = TEAM_CHAOS, InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Unit", BuffName = "TT_BossBuff", BuffAddType = BUFF_RENEW_EXISTING,
          StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 120, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
  } },
}
