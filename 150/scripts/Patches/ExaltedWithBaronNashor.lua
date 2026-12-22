-- NOT RETAIL. ExaltedWithBaronNashor (1.0.0.132 script) on the 1.0.0.150 protocol: the pulse effect of its heal every 5 s
-- (InnervatingLocket_itm.troy) is gone. The 132 stub preloads it, the 150 stub preloads nashor_rune_buf.troy alone, and Riot's server
-- never sent it (1.0.0.150/151 replays: 113 adds of the buff, 157 nashor_rune_buf, 0 InnervatingLocket_itm). The heal itself stays.
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "InnervatingLocket_itm.troy" }, Blocks = {} },
}
