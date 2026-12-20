-- CharScriptXinZhao (1.0.0.132 character script): the Challenge buff XenZhaoPuncture is added again on resurrection as BUFF_Internal, while
-- the first add (CharOnActivate) is BUFF_Aura. Riot's server sent XenZhaoPuncture typed Aura (1) every time
-- (1.0.0.151 replays: 9 adds, type 1, 25000 s and 24935 s). The buff persists through death and the re-add replaces it, so as Internal
-- (never sent on 150) the Challenge icon would leave the client after Xin Zhao's first death. Choice: no replay shows a resurrection re-add.
Patches = {
  { Global = "CharOnResurrectBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "XenZhaoPuncture" }, Set = { BuffType = BUFF_Aura } },
}
