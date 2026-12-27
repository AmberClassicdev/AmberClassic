-- NOT RETAIL. Malzahar's 1.0.0.132 character script. His passive buff AlZaharVoidlingDetonation is an internal buff there, which the client is not sent;
-- Riot's 1.0.0.150 server sent it as an aura from the start of the game (one 1.0.0.150 replay and three of 1.0.0.151), with the icon and the
-- tooltip its 1.0.0.150 stub names (AlZahar_VoidlingReady.dds, AlZaharSummonVoidling).
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "AlZaharVoidlingDetonation" }, Set = { BuffType = BUFF_Aura } },
}
