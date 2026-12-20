-- NOT RETAIL. CassiopeiaNoxiousBlast (1.0.0.132 script): the buff stays on the server (ServerOnlyBuff150, BbBuffRuntime.SpellBuffAdd).
-- Riot's server never sent the buff the Noxious Blast placeholder carries: no BuffAdd2 of that name in the 1.0.0.150/151 replays
-- (150/replays: 128 casts of Noxious Blast), where each cast still sent its CassNoxiousSnakePlane and CassNoxious_tar effects.
-- Both effects go out with no target unit (target 0, unbound, 58 of 58 in the replays); the 132 script names "Target".
Patches = {
  { Global = "ServerOnlyBuff150", Value = true, New = true },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "CassNoxiousSnakePlane_green.troy" }, Set = { TargetObjectVar = "Nothing" } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "CassNoxious_tar.troy" }, Set = { TargetObjectVar = "Nothing" } },
}
