-- NOT RETAIL. MalphiteShieldEffect (1.0.0.132 script) adds MalphiteShieldBeenHit as BUFF_Internal; Riot's 1.0.0.150 server sent it as BUFF_CombatEnchancer (type 2, hidden byte
-- clear: 57 adds in the replays of 150/replays). A BUFF_Internal buff never reaches the 150 client (no type-0 BuffAdd2 among Riot's 276 385), so the
-- adds carry Riot's type.
-- Its 8 s are 10 s: no add of that server announced 8 s (52 of 57 announce 10 s, the others less than what a hit had left), and the 1.0.0.150
-- tooltip (game_buff_tooltip_MalphiteShield) and the wiki of 12 November 2012 say the shield comes back after 10 seconds without damage.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "MalphiteShieldBeenHit" },
    Set = { BuffType = BUFF_CombatEnchancer, Duration = 10 } },
}
