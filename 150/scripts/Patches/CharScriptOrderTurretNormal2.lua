-- NOT RETAIL. CharScriptOrderTurretNormal2 (1.0.0.132 script, which still runs on 1.0.0.150).
-- The turret ignores 30% of its target's armor, not the 1.0.0.132 script's 20%. Patch notes V1.0.0.139: "Turret base damage reduced but armor
-- penetration and damage to minions increased." The amount is measured: turret hits on champions in Riot replays of 1.0.0.150 and 1.0.0.151
-- match 30% (41 of 85, 999 of 1536 to 0.15%) and never 20% (0, 1), on the Rift, the Twisted Treeline and the Proving Grounds.
Patches = {
  { Global = "UpdateSelfBuffStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncPercentArmorPenetrationMod" }, Set = { Delta = 0.3 } },
}
