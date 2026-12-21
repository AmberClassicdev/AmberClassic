-- NOT RETAIL. GarenJusticePreCast, Demacian Justice (R)'s wind-up (1.0.0.132 script): the script keeps two effects in one variable (KIRHand) and
-- removes that variable when the buff ends. Riot's 1.0.0.150/151 servers removed the second (garen_damacianJustice_cas_sword) and never the first
-- (garen_damacianJustice_cas_instant, 0 of 22), which plays to its end; the engine kills both, so the first goes to its own variable.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "garen_damacianJustice_cas_instant.troy" },
    Set = { EffectIDVar = "Shown" } },
}
