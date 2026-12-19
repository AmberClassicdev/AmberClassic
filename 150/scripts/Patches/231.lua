-- NOT RETAIL. Mastery 231, Deadliness (1.0.0.132 script: 1% critical strike chance per point) at its 1.0.0.150 form. Patch notes V1.0.0.133,
-- Masteries: "Deadliness changed to 0.5 Attack Damage per level (9 Attack Damage at champion level 18) at 4 points from 4% Critical Strike
-- Chance." The 1.0.0.150 client text gives each point: game_mastery_level1desc_231 "+0.125 Attack Damage per level" to
-- game_mastery_level4desc_231 "+0.5 Attack Damage per level (+9 Attack Damage at champion level 18)". The blocks have the shape of mastery
-- 243's 1.0.0.132 script (a figure per champion level added to a flat stat); the 1.0.0.150 script itself is not in any release.
Patches = {
  { Global = "UpdateSelfBuffStatsBuildingBlocks", Function = "BBMath", Where = { Src2Var = "TalentLevel", DestVar = "CriticalMod" }, Set = { Src1Value = 0.125 } },
  { Global = "UpdateSelfBuffStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncFlatCritChanceMod" }, Blocks = {
      { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
      { Function = BBMath, Params = { Src1Var = "CriticalMod", Src2Var = "OwnerLevel", Src1Value = 0, Src2Value = 0, DestVar = "CriticalMod", MathOp = MO_MULTIPLY } },
      { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", DeltaVar = "CriticalMod", Delta = 0 } },
    } },
}
