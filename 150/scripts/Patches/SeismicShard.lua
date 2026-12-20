-- NOT RETAIL. SeismicShard (1.0.0.132 script). Glacial Malphite (skin 5, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads
-- seismicshard_tar_glacial, and Riot's server sent it on the target, bound to it with no bone, in its own packet (1.0.0.151 replay 707c7a20:
-- 18; 1.0.0.152 replay 4a5e7a61, skin 5 only: 36). The spell record's own hit effects (SeismicShard_tar, BloodSlash) came with it in 11 of
-- the 31 shards of 4a5e7a61 and all 15 of 707c7a20 that carry the variant, with no rule found for the rest: they stay as they are (a choice).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "MalphiteSkin150" } },
    { Function = BBIf, Params = { Src1Var = "MalphiteSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "SeismicShard_tar_Glacial.troy", Flags = 0,
          EffectIDVar = "GlacialShard150", TargetObjectVar = "Target", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  } },
}
