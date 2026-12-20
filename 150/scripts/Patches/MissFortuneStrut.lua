-- NOT RETAIL. MissFortuneStrut (1.0.0.132 script) adds MissFortuneStrutDebuff as BUFF_Internal; Riot's 1.0.0.150 server sent it as BUFF_CombatEnchancer (type 2, hidden byte
-- clear: 34 adds in the replays of 150/replays). A BUFF_Internal buff never reaches the 150 client (no type-0 BuffAdd2 among Riot's 276 385), so the
-- adds carry Riot's type.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "MissFortuneStrutDebuff" },
    Set = { BuffType = BUFF_CombatEnchancer } },
  { Global = "BuffOnAllowAddBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "MissFortuneStrutDebuff" }, Count = 9,
    Set = { BuffType = BUFF_CombatEnchancer } },
}
