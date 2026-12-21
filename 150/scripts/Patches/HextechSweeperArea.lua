-- NOT RETAIL. HextechSweeperArea (1.0.0.132 buff script) with the vision of its area for the 10 seconds of the 1.0.0.150 active
-- (Spells/HextechSweeper.lua); the 132 bubble ends after 6. The 6 seconds of OdinLightbringer on the units it reveals stay.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBAddPosPerceptionBubble", Set = { Duration = 10 } },
}
