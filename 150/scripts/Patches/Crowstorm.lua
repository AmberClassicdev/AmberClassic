-- NOT RETAIL. Crowstorm (1.0.0.132 script): the end of the channel has no target, so the flashes of Fiddlesticks' jump name none and aim at the
-- world origin, as Riot's 1.0.0.151 server sent them (summoner_flashback, Summoner_Cast and summoner_flash of the three Crowstorms read).
Patches = {
  { Global = "ChannelingSuccessStopBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "summoner_flashback.troy" }, Set = { TargetObjectVar = "Nothing" } },
  { Global = "ChannelingSuccessStopBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "summoner_cast.troy" }, Set = { TargetObjectVar = "Nothing" } },
  { Global = "ChannelingSuccessStopBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "summoner_flash.troy" }, Set = { TargetObjectVar = "Nothing" } },
}
