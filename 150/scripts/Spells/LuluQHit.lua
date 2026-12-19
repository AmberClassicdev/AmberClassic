-- Lulu, Glitterlance: the mark of a hit (see LuluQMissile.lua), hidden, so that the two lances of one cast strike an enemy once.
-- NOT RETAIL: written for Amberline. The 150 file of this buff preloads Lulu_Q_mis_tar_01.troy and nothing else: the hit's effect is
-- drawn here, on the unit struck (RiotZed's 4.17 notes, kit.lulu.traffic-417: bound to and aimed at the unit).
AutoBuffActivateEffect = nil
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "Lulu_Q_mis_tar_01.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Hit" } },
}
