-- NOT RETAIL. SowTheWind, Zephyr (W) (1.0.0.132 script). When the passive buff comes back (W off cooldown), its OnBuffActivate draws
-- SowTheWind_tar.troy on Janna beside SowTheWind_buf.troy at her head. Riot's 1.0.0.151 traffic (150/replays/151) sends SowTheWind_buf on its
-- own in every such packet (43) and SowTheWind_tar only on the units the W hits (31 packets for 33 hits of 35 casts), never with the buff:
-- the passive's create of SowTheWind_tar is removed. No 1.0.0.150 replay has a Janna cast. Riot's create of SowTheWind_buf names no bone
-- (47 of 47); the 132 script hangs it on her head.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "SowTheWind_tar.troy" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "SowTheWind_buf.troy" },
    Remove = { "BoneName", "TargetBoneName" } },
}
