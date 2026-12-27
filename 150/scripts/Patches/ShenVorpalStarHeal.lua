-- NOT RETAIL. Vorpal Blade's heal on an ally (1.0.0.132 script). The 1.0.0.150 tooltip says "This unit is being healed @f1@ Health per second"; the 132 script
-- never fills it. Riot's servers sent the heal of one second as the first value (0x7D, nine 1.0.0.151 replays: 5.232 for a Shen at level 1).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "LifeTapMod", ValueVarTable = "InstanceVars", Index = 1 } },
  } },
}
