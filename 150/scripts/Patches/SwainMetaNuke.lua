-- NOT RETAIL. SwainMetaNuke (1.0.0.132 script, a bird of Ravenous Flock). 1.0.0.150 switched the record's hit effect off (HaveHitEffect 0) and its
-- script, not shipped, preloads swain_ult_tar.troy: Riot's server drew it on each unit hit in the script's form (1.0.0.150/151 replays: 52 of 52,
-- flags 0x20, bound to and aimed at the unit). The engine's pass does not repeat it.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "swain_ult_tar.troy", Flags = 0, TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
}
