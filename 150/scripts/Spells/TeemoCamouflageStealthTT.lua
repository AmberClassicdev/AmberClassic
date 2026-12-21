-- Teemo, Camouflage: 40 % attack speed for 3 s after stealth (150 tooltip). NOT RETAIL: written for Amberline. The 1.0.0.150 stub holds the icon and
-- the name of the 1.0.0.132 CamouflageBuff; the effect is that script's (IncPercentAttackSpeedMod 0.4). Added by CamouflageStealth.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0.4 } },
}
