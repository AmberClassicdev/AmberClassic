-- NOT RETAIL: written by hand for 1.0.0.150. Hidden timer that ends the Venomous Bite hit effect (Elise_spider_Q_tar.troy, whose smoke and poison last 3 s): Riot's 150/151 server killed it 0.17 s after making it (269 of 269 hits, median 0.17),
-- and the particle does not end on its own. The client builds no buff from a name it has no script for, so this one only runs here.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
}
