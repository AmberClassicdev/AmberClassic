-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Hidden, 1 s, on Elise each time Skittering Frenzy heals her (see EliseR and EliseSpiderlingStats); Riot's server sent it so.
-- Riot killed Elise_human_W_heal_buff.troy (made on each heal, bound to Elise) 0-1.4 s later in 667 of 670 cases and the particle never
-- ends on its own, so it ends with this buff; a heal that comes while it still shows replaces it (EliseR, EliseSpiderlingStats).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "HealFx", EffectIDVarTable = "CharVars" } },
}
