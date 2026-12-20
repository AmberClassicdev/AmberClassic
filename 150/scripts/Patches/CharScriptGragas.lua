-- NOT RETAIL. CharScriptGragas (1.0.0.132 character script) with the Happy Hour heal buff at the length Riot's 1.0.0.150 server sends.
-- The 132 script adds GragasPassiveHeal for 4.3 s; in the Riot 150/151 replay traffic every BuffAdd2 of GragasPassiveHeal carries 4.0 s
-- (208 adds). The buff heals one percent of maximum health every 1.9 s, so both heals (1.9 s and 3.8 s) still fall inside 4.0 s.
Patches = {
  { Global = "CharOnSpellCastBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "GragasPassiveHeal" }, Set = { Duration = 4 } },
}
