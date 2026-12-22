-- NOT RETAIL. GarenBladestorm, Judgment (E) (1.0.0.132 script) with the 1.0.0.145 rework (patch notes 1.0.0.145, riftpatchnotes.com; the 150
-- tooltip): each second 20/45/70/95/120 plus 70/80/90/100/110% of total attack damage (132: 50-210 plus 140% of bonus attack damage); 75% to
-- units other than champions (132: 50%); no slow removal on activation and no slow reduction while spinning. The script deals half of the
-- second each 0.5 s: the base half is a BbScriptOverridesLine row (10/22.5/35/47.5/60), and the patch takes (0.3 + 0.05 x rank) of total
-- attack damage per tick in place of 0.7 of bonus attack damage. The crit part (the ratio part times the crit damage) is kept as shipped.
-- Same notes: "Ignores unit collision during Judgment but takes a 20% movement speed penalty when spinning through minions". The 132 script
-- already ghosts him; the penalty is added: while an enemy minion stands within 100 of him (a choice: the notes give no distance; 100 is
-- about the sum of the two collision radii, so "through" a minion), his movement speed is 20% lower.
-- The penalty is a multiplicative slow, as before 0.1.28: the two clear cases in Riot's replays, one 1.0.0.151 game, leave 0.8 of the speed with
-- a bonus on him (401.7 to 321.4); none points to a sum with his bonuses.
-- The end of the spin fades out of Spell3: the shipped call says Blend = false, Riot's 1.0.0.150/151 servers sent the blended stop
-- (0x28 flags 3) every time. The clip itself is not locked: flags 0x81 on 739 of 739 plays (the shipped call says Lock = true, 0xA1).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBPlayAnimation", Where = { AnimationName = "Spell3" }, Set = { Lock = false } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBStopCurrentOverrideAnimation", Where = { AnimationName = "Spell3" }, Set = { Blend = true } },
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
  { Global = "BuffOnUpdateActionsBuildingBlocks", Append = {
    { Function = BBSetVarInTable, Params = { DestVar = "ThroughMinions", DestVarTable = "InstanceVars", SrcValue = false } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 100,
      Flags = "AffectEnemies AffectMinions ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "ThroughMinions", DestVarTable = "InstanceVars", SrcValue = true } },
    } },
  } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "ThroughMinions", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.2 } },
    } },
  } },
}
