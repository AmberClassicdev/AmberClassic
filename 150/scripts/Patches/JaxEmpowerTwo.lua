-- NOT RETAIL. JaxEmpowerTwo (1.0.0.132 script, Jax's Empower). Both glows of the readied weapon hang on R_hand in the 132 script; Riot's 150 server
-- named BUFFBONE_CSTM_WEAPON_1, a bone of the 150 Jax (1.0.0.150/151 replays: 446 of 446 of each).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "armsmaster_empower_self_01.troy" },
    Set = { BoneName = "BUFFBONE_CSTM_WEAPON_1" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "armsmaster_empower_buf.troy" },
    Set = { BoneName = "BUFFBONE_CSTM_WEAPON_1" } },
}
