-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- The 0.5 s of Rappel's descent on an enemy: Elise stays out of reach until she is down (see EliseSpiderEInitial for the sources).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
}
OnBuffDeactivateBuildingBlocks = {
  -- Riot killed the landing indicator (Elise_spider_E_enemy_spiderindicator.troy, which lasts 4.2 s on its own) about when she landed.
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "DescentIndicator", EffectIDVarTable = "CharVars" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBUnlockAnimation, Params = { OwnerVar = "Owner", Blend = true } },
}
