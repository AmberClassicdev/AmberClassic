-- NOT RETAIL. VolibearPassiveHealCheck (1.0.0.132 script): the passive's cooldown shows as a BUFF_Aura, as in Riot's replays (1.0.0.151 to
-- 1.0.0.154: all 102 VolibearPassiveCD go out with type 1, 120 seconds). The patch notes name no such change after 1.0.0.150.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "VolibearPassiveCD" }, Count = 1, Set = { BuffType = BUFF_Aura } },
}
