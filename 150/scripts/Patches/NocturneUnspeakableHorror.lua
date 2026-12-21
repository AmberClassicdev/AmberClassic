-- NOT RETAIL. NocturneUnspeakableHorror (1.0.0.132 script). The two tethers reach the victim's chest bone on Riot's 150 server (1.0.0.151 replays:
-- 33 of 33 per hand), its spine in the 132 script.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "NocturneUnspeakableHorror_beam.troy" },
    Set = { TargetBoneName = "C_BUFFBONE_GLB_CHEST_LOC" }, Count = 2 },
}
