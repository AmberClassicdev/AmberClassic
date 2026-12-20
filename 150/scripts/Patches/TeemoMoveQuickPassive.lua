-- NOT RETAIL. TeemoMoveQuickPassive (1.0.0.132 script) adds TeemoMoveQuickDebuff as BUFF_Internal; Riot's 1.0.0.150 server sent it as BUFF_CombatEnchancer (type 2, hidden byte
-- clear: 19 adds in 1.0.0.150, 288 in 1.0.0.151 in the replays of 150/replays). A BUFF_Internal buff never reaches the 150 client (no type-0 BuffAdd2 among Riot's 276 385), so the
-- adds carry Riot's type.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "TeemoMoveQuickDebuff" }, Count = 2,
    Set = { BuffType = BUFF_CombatEnchancer } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "TeemoMoveQuickDebuff" },
    Set = { BuffType = BUFF_CombatEnchancer } },
}
