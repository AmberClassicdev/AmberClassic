-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Spirit of Dread's syphon (ExtraSpell6; the record's missile is Hecarim_w_syphon.troy): it carries no damage and no heal, its arrival
-- shows hecarim_w_heal_buf.troy, the effect the 150 stub preloads, on Hecarim (see HecarimW).
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "hecarim_w_heal_buf.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
}
