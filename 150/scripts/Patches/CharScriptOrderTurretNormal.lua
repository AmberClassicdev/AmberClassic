-- NOT RETAIL. CharScriptOrderTurretNormal (1.0.0.132 script, which still runs on 1.0.0.150): the Summoner's Rift outer turret. Patch notes V1.0.0.143,
-- General: "On Summoner's Rift outer turret vision range increased to 1095 from 800." The 800 is the BubbleSize this script hands to
-- TurretBonusHealth (the turret's stealth-revealing perception bubble). 2012 wiki, Turret: "Turret's sight range is 1095 units and attack
-- range is 800 (as of 7/19/12)".
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "BubbleSize", SrcValue = 800 }, Set = { SrcValue = 1095 } },
}
