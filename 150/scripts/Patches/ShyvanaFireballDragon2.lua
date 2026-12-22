-- NOT RETAIL. ShyvanaFireballDragon2 (1.0.0.132 script): the armor reduction is a BUFF_Shred, as in Riot's replays (1.0.0.151 and 1.0.0.152: every
-- ShyvanaFireballMissile and ShyvanaFireballMissileMinion goes out with type 27, 4 seconds, in both forms; 1.0.0.151 changed nothing of Shyvana).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "ShyvanaFireballMissile" }, Count = 1, Set = { BuffType = BUFF_Shred } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "ShyvanaFireballMissileMinion" }, Count = 1, Set = { BuffType = BUFF_Shred } },
}
