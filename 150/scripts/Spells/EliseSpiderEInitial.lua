-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Rappel. On an enemy: Elise and her spiderlings lift into the air, then come down on it. On the ground: they lift into the air,
-- untargetable for Effect4 (2) s, and the slot becomes EliseSpiderEDescent, which brings her down on an enemy within its CastRange;
-- without it she lands where she rose. Rappel's cooldown starts when she lands.
-- Reconstruction: how the server presents it (the clips Ult_C, Ult_D and Ult_E played by the server, the dragline, the ground marks, the
-- sounds, the 0.5 s climb before she can come down or vanish, 2.5 s in all, 0.5 s out of reach as she lands) follows the 4.14 traffic
-- the RiotZed 4.17 kit records (git.riotzed.com/RiotZed/server-public, MIT, content/kits/authored/elise.lua). The 150 client's files
-- agree: the three clips are in EliseSpider's blend file (Ult_C lifts the root to 1743, Ult_D holds it there, Ult_E brings it down
-- and plays Elise_spider_E_land.troy by itself), and the 150 stub of EliseSpiderE preloads these particles and EliseUnlockAnimation.
-- The record's flags name only Elise (AlwaysSelf | Instacast); which units an enemy cast may take is read from the second cast's record.
UnitTargetFlagsOf150 = "EliseSpiderEDescent"
SelfExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 4 } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "Duration" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderE", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.25 } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelTarget", SrcVar = "Target" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 1 } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelClimb", SrcValue = 1 } },
  } },
}
