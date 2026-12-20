-- NOT RETAIL. PoppyValiantFighter (1.0.0.132 script, Poppy's passive). The 1.0.0.150 stub preloads poppyvaliantfighter_eff.troy, which the
-- 132 script never draws; Riot's server sent it on Poppy, bound to her with no bone (1.0.0.152 replays 432f7b1c and 5f42f14b: 45 and 25 times,
-- no 1.0.0.150/151 replay has a Poppy). Drawn when the passive halves a hit (the damage above 10% of her current health), the only moment the
-- script acts; the replays do not show the hit amounts, so that moment is a choice.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBMath", Where = { DestVar = "DamageAmount", MathOp = "MO_ADD" }, Count = 1, Blocks = {
      { Function = "Matched" },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "PoppyValiantFighter_eff.troy", Flags = 0,
          EffectIDVar = "Valiant150", TargetObjectVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
}
