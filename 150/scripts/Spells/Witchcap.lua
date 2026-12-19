-- NOT RETAIL. Wooglet's Witchcap's unique passives (1.0.0.150): +10% Movement Speed and +25% Ability Power. Numbers: the item's description in the 1.0.0.150 client text.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0.1 } },
  { Function = BBIncStat, Params = { Stat = IncPercentMagicDamageMod, TargetVar = "Owner", Delta = 0.25 } },
}
