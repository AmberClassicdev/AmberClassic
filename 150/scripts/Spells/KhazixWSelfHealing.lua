-- NOT RETAIL. Void Spike's heal mark (1.0.0.150): the spike that heals Kha'Zix puts it on him (KhazixWMissile.lua), so that one cast heals
-- him once. The 150 file of this buff preloads khazix_w_heal.troy and nothing else; it is drawn here, on Kha'Zix, when the mark is added.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_w_heal.troy", Flags = 0, EffectIDVar = "Heal", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
