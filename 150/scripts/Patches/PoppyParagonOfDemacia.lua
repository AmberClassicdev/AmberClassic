-- NOT RETAIL. PoppyParagonOfDemacia (1.0.0.132 script, Poppy's W). Its ten adds of PoppyParagonStats (the stacks of the passive) were
-- BUFF_Internal, which never reaches the 150 client; Riot sent them as BUFF_CombatEnchancer (see PoppyParagonManager.lua: 1.0.0.135 stack
-- count over the icon, 1.0.0.152 replays).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "PoppyParagonStats", BuffType = "BUFF_Internal" }, Count = 10,
    Set = { BuffType = BUFF_CombatEnchancer } },
}
