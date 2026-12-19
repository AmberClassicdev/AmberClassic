-- NOT RETAIL. Locket of the Iron Solari's aura (1.0.0.150): +15 Health Regen per 5 seconds (3 per second, the unit of the stat). Numbers: the item's description in the 1.0.0.150 client text.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatHPRegenMod, TargetVar = "Owner", Delta = 3 } },
}
