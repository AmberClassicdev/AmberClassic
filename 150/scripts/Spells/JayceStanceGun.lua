-- NOT RETAIL. Mercury Cannon stance, 1.0.0.150. Jayce's attack range goes from the hammer's 125 (his character data) to 500: +375, the
-- RiotZed public source's number (the 150 data does not hold the cannon's range).
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 375}},
}
