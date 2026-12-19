-- NOT RETAIL. Sona's 1.0.0.132 character script with the 1.0.0.143 change "All auras persistence durations reduced to 1 from 2" (patch notes,
-- Sona's patch history on the League of Legends wiki). The script renews her playing song's aura on herself every 0.5 s; when she switches
-- songs, the old aura keeps its last duration. That duration goes from 2 to 1 s. Nothing else of the script changes.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SonaHymnofValorAura", Duration = 2 }, Set = { Duration = 1 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SonaAriaofPerseveranceAura", Duration = 2 }, Set = { Duration = 1 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SonaSongofDiscordAura", Duration = 2 }, Set = { Duration = 1 } },
}
