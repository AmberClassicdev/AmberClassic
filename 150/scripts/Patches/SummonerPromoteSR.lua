-- NOT RETAIL. SummonerPromoteSR (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: CastingBreaksStealth = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not. Patch notes V1.0.0.139, Summoner Spells: "Ignite and Promote now break stealth when cast."
-- Summoner's Insight (mastery 411, AvatarVars.utilityMastery, as SummonerFlash and SummonerTeleport read it): the 1.0.0.132 script never reads
-- it for Promote. Patch notes V1.0.0.144, Masteries: "Summoner's Insight now correctly works with Promote; it now correctly grants bonus
-- defensive stats". 2012 wiki, Summoner's Insight: "Promote: Increases promoted minion's bonus defensive stats by 15%."
-- Reconstruction: the three defensive bonuses the script computes (BonusHealth, BonusArmor, TotalMR) are multiplied by 1.15 before they go
-- to the buff; which stats the original counted as "defensive" is not written anywhere.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars" }, Count = 2,
    Before = {
      { Function = BBIf, Params = { Src1Var = "utilityMastery", Src1VarTable = "AvatarVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "BonusHealth", Src1Value = 0, Src2Value = 1.15, DestVar = "BonusHealth", MathOp = MO_MULTIPLY } },
      } },
    } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "BonusArmor", DestVarTable = "NextBuffVars" },
    Before = {
      { Function = BBIf, Params = { Src1Var = "utilityMastery", Src1VarTable = "AvatarVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "BonusArmor", Src1Value = 0, Src2Value = 1.15, DestVar = "BonusArmor", MathOp = MO_MULTIPLY } },
      } },
    } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "TotalMR", DestVarTable = "NextBuffVars" },
    Before = {
      { Function = BBIf, Params = { Src1Var = "utilityMastery", Src1VarTable = "AvatarVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "TotalMR", Src1Value = 0, Src2Value = 1.15, DestVar = "TotalMR", MathOp = MO_MULTIPLY } },
      } },
    } },
  { Global = "CastingBreaksStealth", Value = true, New = true },
}
