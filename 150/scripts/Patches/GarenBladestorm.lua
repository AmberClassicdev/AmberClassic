-- NOT RETAIL. GarenBladestorm, Judgment (E) (1.0.0.132 script) with the 1.0.0.145 rework (patch notes 1.0.0.145, riftpatchnotes.com; the 150
-- tooltip): each second 20/45/70/95/120 plus 70/80/90/100/110% of total attack damage (132: 50-210 plus 140% of bonus attack damage); 75% to
-- units other than champions (132: 50%); no slow removal on activation and no slow reduction while spinning. The script deals half of the
-- second each 0.5 s: the base half is a BbScriptOverridesLine row (10/22.5/35/47.5/60), and the patch takes (0.3 + 0.05 x rank) of total
-- attack damage per tick in place of 0.7 of bonus attack damage. The crit part (the ratio part times the crit damage) is kept as shipped.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBMath", Where = { DestVar = "RatioDamage" },
    Blocks = {
      { Function = BBMath, Params = { Src2Var = "Level", Src1Value = 0.05, Src2Value = 0, DestVar = "TickRatio", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src2Var = "TickRatio", Src1Value = 0.3, Src2Value = 0, DestVar = "TickRatio", MathOp = MO_ADD } },
      { Function = "Matched", Set = { Src1Var = "TickRatio", Src2Var = "totalDamage" } },
    } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBMath", Where = { DestVar = "DamageToDeal", Src1Var = "DamageToDealHero" },
    Set = { MathOp = MO_MULTIPLY, Src2Value = 0.75 } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBMath", Where = { DestVar = "CritMinion", Src1Var = "CritHero" },
    Set = { MathOp = MO_MULTIPLY, Src2Value = 0.75 } },
  { Global = "BuffOnAllowAddBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Owner", Src2Var = "Attacker" }, Blocks = {} },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffRemoveType", Where = { Type = "BUFF_Slow" }, Blocks = {} },
}
