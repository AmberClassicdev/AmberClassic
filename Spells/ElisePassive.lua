-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Spider Swarm (see CharScriptElise). At Elise's death the form ends and the readied spiderlings are lost, as in the RiotZed 4.17 kit (git.riotzed.com/RiotZed/server-public, MIT)
-- (the 150 rule is not known).
BuffOnDeathBuildingBlocks = {
  { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "EliseSpiderlingsReady" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseR", ResetDuration = 0 } },
}
-- Spider Swarm's tooltip (the 150 client fills it from the script; Riot's replays, Elise's buff slot 3): @f3@ = the most spiderlings she can
-- ready, EliseR's Effect5 at the rank of Spider Form (2, 3, 4, 5), the number EliseHumanQ and EliseHumanE cap the brood at. Riot also sends
-- @f1@ (10 to 40) and @f2@ (the brood in hand); the text draws neither.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "TipLevel" } },
  { Function = BBIf, Params = { Src1Var = "TipLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "TipBrood", Effect = 5, SpellName = "EliseR", LevelVar = "TipLevel" } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "TipBrood", Index = 3 } },
  } },
}
