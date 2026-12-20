-- DrainChannel, Fiddlesticks' Drain (W) (1.0.0.132 script). The tether is drawn from Fiddlesticks' C_BuffBone_Glb_Chest_Loc to the
-- target's C_BuffBone_Glb_Chest_Loc, not spine to spine: the bones Riot's 150/151 server named (45 of 45 in the replays).
Patches = {
  { Global = "ChannelingStartBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Drain.troy" }, Set = { BoneName = "C_BuffBone_Glb_Chest_Loc", TargetBoneName = "C_BuffBone_Glb_Chest_Loc" } },
}
