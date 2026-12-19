-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Elise. Spider Swarm (ElisePassive): in human form a spell that hits an enemy readies a spiderling (EliseSpiderlingsReady, up to
-- EliseR's Effect5); Spider Form summons them. The spider form is EliseR (a buff that pushes the EliseSpider character with its spells);
-- Human Form (EliseRSpider) removes it. Each form keeps its own cooldowns (CharVars.Ready<form><slot>, the time a slot is ready again),
-- as Nidalee's AspectOfTheCougar does in 1.0.0.132 and as the RiotZed 4.17 kit (git.riotzed.com/RiotZed/server-public, MIT) does.
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ElisePassive", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyH0", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyH1", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyH2", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyS0", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyS1", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ReadyS2", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 0 } },
}
