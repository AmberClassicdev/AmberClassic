-- NOT RETAIL. CaitlynAceintheHole, Ace in the Hole (R) (1.0.0.132 script) with the 1.0.0.142 channel: 1.25 s -> 1 s (patch notes 1.0.0.142,
-- riftpatchnotes.com). The range (2000/2500/3000, same notes) is in the player's 150 spell data already.
-- The aiming laser ends on the target's C_BuffBone_Glb_Chest_Loc, not its spine: the bone Riot's 150 server named (48 of 48 in the replays).
Patches = {
  { Global = "ChannelDuration", Value = 1 },
  { Global = "ChannelingStartBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "caitlyn_laser_beam_01.troy" }, Set = { TargetBoneName = "C_BuffBone_Glb_Chest_Loc" } },
}
