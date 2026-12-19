-- NOT RETAIL. GarenCommandKill, Courage's passive (1.0.0.132 script) with the 1.0.0.145 change "passively increase armor and magic resist by 20%
-- rather than 0 to 25 based on kills" (patch notes 1.0.0.145, riftpatchnotes.com; the 150 tooltip's Effect5). The kill stacking is left out
-- and the buff (added by CharScriptGaren once Courage is learned) raises armor and magic resist by 20%.
Patches = {
  { Global = "BuffOnKillBuildingBlocks", Function = "BBIf", Where = { Src1Var = "TotalBonus" }, Blocks = {} },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Append = {
    { Function = BBIncStat, Params = { Stat = IncPercentArmorMod, TargetVar = "Owner", Delta = 0.2 } },
    { Function = BBIncStat, Params = { Stat = IncPercentSpellBlockMod, TargetVar = "Owner", Delta = 0.2 } },
  } },
}
