-- NOT RETAIL. Hexdrinker's shield buff (1.0.0.132 script, which still runs on 1.0.0.150 for Hexdrinker and Maw of Malmortius). Patch notes
-- V1.0.0.146: "The following items will now display their cooldown on the item itself, rather than with a buff: Maw of Malmortius,
-- Hexdrinker, ...". Riot's replays (150/151: 83 shields) never send HexdrinkerTimerCD, the buff the 132 script adds for the rest of the
-- minute when the shield goes; the item scripts write the item slot's cooldown instead (Patches/3155.lua, Items/3156.lua).
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "HexdrinkerTimerCD" }, Blocks = {} },
}
