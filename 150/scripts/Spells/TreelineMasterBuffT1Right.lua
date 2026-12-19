-- NOT RETAIL. One altar held (1.0.0.150, the new Twisted Treeline): the tier the team's champions carry while their team holds the
-- East altar alone (TwistedTreelineScript). Tooltip game_buff_tooltip_TreelineMasterBuffT1: "1 Altar Controlled, +4 Gold per Kill".
-- "When one altar is captured, it will grant +4 gold on kills, much like Loaded Dice" (LoL wiki, page Altar, revision of 12 November
-- 2012); 1.0.0.151 lowered it: "Altars now grant a 3 gold bonus per kill, down from 4" (patch notes V1.0.0.151). Every unit the holder
-- is credited with killing pays it (BuffOnKill), as Loaded Dice's does.
BuffOnKillBuildingBlocks = {
  { Function = BBIncGold, Params = { TargetVar = "Owner", Delta = 4 } },
}
