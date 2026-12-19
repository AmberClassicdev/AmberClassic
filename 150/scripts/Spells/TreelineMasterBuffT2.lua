-- NOT RETAIL. Two altars held (1.0.0.150, the new Twisted Treeline): the tier the team's champions carry while their team holds both
-- altars (TwistedTreelineScript). Tooltip game_buff_tooltip_TreelineMasterBuffT2: "2 Altars Controlled, +4 Gold per Kill, +10% Attack
-- Damage, +10% Ability Power". "When two altars are captured it will also grant +10% attack damage and ability power" (LoL wiki, page
-- Altar, revision of 12 November 2012). The percentages are of the total, as the client's stat modifiers apply them
-- (IncPercentPhysicalDamageMod, IncPercentMagicDamageMod).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentPhysicalDamageMod, TargetVar = "Owner", Delta = 0.1 } },
  { Function = BBIncStat, Params = { Stat = IncPercentMagicDamageMod, TargetVar = "Owner", Delta = 0.1 } },
}
BuffOnKillBuildingBlocks = {
  { Function = BBIncGold, Params = { TargetVar = "Owner", Delta = 4 } },
}
