-- NOT RETAIL. OrianaDissonanceCountdown (1.0.0.132 script): its adds of OrianaGhost, OrianaGhostMinion are BUFF_Internal; Riot's server sent these buffs as BUFF_Aura (type 1, hidden byte clear:
-- OrianaGhost 334, OrianaGhostMinion 293, OrianaGhostSelf 206 adds in the 1.0.0.151 replays of 150/replays, Orianna unchanged in 151's notes), and a
-- BUFF_Internal buff never reaches the 150 client, so the adds carry Riot's type (as the other adds of the 132 scripts already do).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaGhost", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_Aura } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaGhostMinion", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_Aura } },
}
