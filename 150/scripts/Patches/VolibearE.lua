-- NOT RETAIL. VolibearE (1.0.0.132 script) with the 1.0.0.134 and 1.0.0.139 fixes "Fixed a bug where Majestic Roar could reduce minion movement speed
-- to 0" (Volibear's patch history on the League of Legends wiki). The 132 script slows a minion by a further 50%, which with rank 5's own 50% leaves
-- nothing. Riot's replays (151 to 154, 1200 minions) show 130.5 / 125.6 / 120.7 / 115.8 / 111.0 for a minion of 325 at ranks 1 to 5: under the speed
-- soft cap and the fear's 40%, that is a further 49%.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBIncStat", Where = { Delta = -0.5 }, Count = 1, Set = { Delta = -0.49 } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Delta = -0.5 }, Count = 1, Set = { Delta = -0.49 } },
}
