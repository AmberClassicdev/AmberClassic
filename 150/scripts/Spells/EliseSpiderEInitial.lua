-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Rappel: Elise climbs (EliseSpiderE): untargetable, unable to move or attack. Cast on an enemy, she comes down on it 0.5 s later.
-- Cast on the ground, she stays up to Effect4 (2) s more and the slot becomes EliseSpiderEDescent, which brings her down on an enemy
-- within its CastRange; without it she lands where she is. Rappel's cooldown starts when she lands. Reconstruction: the 0.5 s climb and
-- the 2.5 s in all are the RiotZed 4.17 kit (git.riotzed.com/RiotZed/server-public, MIT). Her spiderlings climb with her (untargetable, unable to move or attack) and come down
-- around her.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 4 } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "Duration" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderE", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1 } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelTarget", SrcVar = "Target" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RappelSet", SrcValue = 1 } },
  } },
}
