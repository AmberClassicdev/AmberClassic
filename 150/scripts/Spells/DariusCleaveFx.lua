-- NOT RETAIL: written by hand for 1.0.0.150. Hidden timer that ends the Decimate cast blur (darius_q_aoe_cast.troy): Riot's 150/151 server killed it 0.36 s after making it (1126 of 1127 casts, median 0.36),
-- and the particle does not end on its own. The client builds no buff from a name it has no script for, so this one only runs here.
-- The spray of a blade hit (darius_q_impact_spray.troy) goes with it: 272 of 272 taken down 0.2 to 0.5 s after they were made, same replays.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "CleaveSpray", EffectIDVarTable = "CharVars" } },
}
