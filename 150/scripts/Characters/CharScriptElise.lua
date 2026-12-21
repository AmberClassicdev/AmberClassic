-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Elise. Spider Swarm (ElisePassive): in human form a spell that hits an enemy readies a spiderling (EliseSpiderlingsReady, up to
-- EliseR's Effect5); Spider Form summons them. The spider form is EliseR (a buff that pushes the EliseSpider character with its spells);
-- Human Form (EliseRSpider) removes it. Each form keeps its own cooldowns (CharVars.Ready<form><slot>, the time a slot is ready again),
-- as Nidalee's AspectOfTheCougar does in 1.0.0.132 and as the RiotZed 4.17 kit (git.riotzed.com/RiotZed/server-public, MIT) does.
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ElisePassive", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  -- Spider Form is learnt for free at the start: every 1.0.0.150 Riot replay with Elise (6 of 8) sends LevelUpSpell for slot 3 at game time 0,
  -- and none of her skill-point packets ever carries R rank 1 (her level-1 point goes to Q, W or E; R rank 2 comes at level 6).
  { Function = BBIncSpellLevel, Params = { SpellSlotOwnerVar = "Owner", SpellSlot = 3, SlotType = SpellSlots } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyH0", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyH1", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyH2", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyS0", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyS1", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyS2", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 0 } },
}
-- Venomous Bite's lunge starts with the cast, not at its execute: the cast plays the leap clip (EliseSpiderQCast's AnimationName Spell1)
-- from the start, and the bite lands at the execute (EliseSpiderQCast's TargetExecute). The RiotZed 4.17 kit records it from the 4.14 traffic
-- (git.riotzed.com/RiotZed/server-public, MIT): "the leap starts with the cast, at 1200 with gravity 10 ...; the bite lands at the cast's
-- execute". Reconstruction: no 2012 source of the timing.
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "EliseSpiderQCast", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
      { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "TargetPos", SrcVar = "TargetPos" } },
      -- TickRate of one server step: the lunge starts on the buff's first update, and Riot's 1.0.0.151 server starts it 0 to 0.03 s after the
      -- cast (87 of 101 lunges of the replays, 13 more within 0.07 s). Without a TickRate the first update came up to 0.25 s later.
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Target", BuffName = "EliseSpiderQ", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.03, IsHiddenOnClient = true } },
    } },
  } },
}
