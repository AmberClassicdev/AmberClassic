-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Releases the landing clip of Rappel (Ult_E) on Elise or a spiderling, like the shipped UnlockAnimation buff. The 150 stubs of EliseSpiderE
-- and EliseSpiderESpiderling preload this name.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBUnlockAnimation, Params = { OwnerVar = "Owner", Blend = true } },
}
