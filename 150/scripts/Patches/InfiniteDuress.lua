-- NOT RETAIL. InfiniteDuress (1.0.0.132 script: Warwick's ultimate) with the 1.0.0.134 change "Infinite Duress damage changed to 250 / 335 / 420
-- (+2.0 bonus attack damage) from 200 / 300 / 400" (patch notes 1.0.0.134; Warwick's patch history on the League of Legends wiki: +200% bonus AD
-- from +167% total AD). The script reads the total attack damage and multiplies it by 1.667; this patch reads the bonus attack damage instead,
-- and the rows of BbScriptOverrides.Line150.StoZ.cs set 1.667 to 2.0 and the base damage.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBGetTotalAttackDamage", Where = { TargetVar = "Owner", DestVar = "totalAD" },
    Block = { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "totalAD" } } },
}
