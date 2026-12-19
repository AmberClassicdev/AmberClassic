-- NOT RETAIL. TwoShivPoison (1.0.0.132 script: Shaco's Two-Shiv Poison) with the 1.0.0.136 change "AD ratio changed to (+ 100% bonus AD) from
-- (+ 50% AD)" (Shaco's patch history on the League of Legends wiki). The script reads the total attack damage (BBGetTotalAttackDamage) and
-- multiplies it by 0.5; this patch reads the bonus attack damage instead, and the row of BbScriptOverrides.Line150.StoZ.cs sets the 0.5 to 1.0
-- (with the base damage 50 / 90 / 130 / 170 / 210 of the same note).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBGetTotalAttackDamage", Where = { TargetVar = "Owner", DestVar = "AttackDamage" },
    Block = { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "AttackDamage" } } },
}
