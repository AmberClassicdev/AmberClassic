-- NOT RETAIL. Rebirth (Anivia's passive, 1.0.0.132 script): the 240 s wait is a BUFF_Aura on Riot's 1.0.0.150/151 servers (6 of 6 adds), where the
-- 132 script adds a BUFF_CombatEnchancer.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "RebirthCooldown" }, Set = { BuffType = BUFF_Aura } },
}
