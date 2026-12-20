-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A spiderling fades in (hidden, 0.25 s, its own caster): 40 % at once, then opaque in 1.5 s. Riot's 1.0.0.150 traffic (replays of
-- 150/replays): fade (0 s, 0.4) with the spawn, (1.5 s, 1.0) when the buff ends.
OnBuffActivateBuildingBlocks = {
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 0.4, fadeTime = 0, IDVar = "ID", IDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 1, fadeTime = 1.5, IDVar = "ID", IDVarTable = "InstanceVars" } },
}
