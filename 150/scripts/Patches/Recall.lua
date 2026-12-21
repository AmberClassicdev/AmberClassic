-- NOT RETAIL. Recall (1.0.0.132 script): TeleportHome.troy is taken down when the channel ends well too, as teleportarrive.troy is drawn. The 132
-- script does it for a cancelled channel only; Riot's server sent the removal with every finished recall of the 1.0.0.150/151 replays (1849
-- lives of 8.0 s, 2549 removals for 2609 effects; the rest are cut by the end of a recording or of a sight).
Patches = {
  { Global = "ChannelingSuccessStopBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "teleportarrive.troy" }, Blocks = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ParticleID", EffectIDVarTable = "InstanceVars" } },
    { Function = "Matched" },
  } },
}
