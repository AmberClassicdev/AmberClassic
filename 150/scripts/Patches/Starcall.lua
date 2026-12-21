-- NOT RETAIL. Starcall (1.0.0.132 script, Soraka's Q). 1.0.0.150 moved the falling star from the record (HaveHitEffect 0) to its script, not
-- shipped: Riot's server drew it bound to the unit hit, with no target unit (1.0.0.150/151 replays: 1222 of 1222, flags 0x20). The engine's pass
-- does not repeat it.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Starcall_tar.troy", Flags = 0, SpecificUnitOnlyVar = "Owner",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
}
