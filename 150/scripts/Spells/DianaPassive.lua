-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonsilver Blade, the passive buff: +20% attack speed. The every-third-strike cleave is in CharScriptDiana. The 20% is the
-- champion's published passive (wiki, Diana's release text); the 150 record of DianaPassive holds no number for it.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0.2 } },
}
