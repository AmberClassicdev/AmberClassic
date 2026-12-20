-- NOT RETAIL. MissFortuneStrutDebuff (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: NonDispellable = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not.
-- Its renewals of itself were BUFF_Internal; Riot's 1.0.0.150 server sent the buff as BUFF_CombatEnchancer (type 2, 34 adds in the replays of
-- 150/replays), and a BUFF_Internal buff never reaches the 150 client, so they carry Riot's type.
Patches = {
  { Global = "NonDispellable", Value = true, New = true },
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "MissFortuneStrutDebuff" },
    Set = { BuffType = BUFF_CombatEnchancer } },
  { Global = "BuffOnAllowAddBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "MissFortuneStrutDebuff" }, Count = 9,
    Set = { BuffType = BUFF_CombatEnchancer } },
}
