-- NOT RETAIL. PowerBall (1.0.0.132 script) with the hop Rammus makes on impact. Riot's 1.0.0.151/152 servers send it with every hit (206 of 206,
-- in the packet of the victims' pushes; the 151 and 152 notes change nothing of the spell): 80 units forward at 150, gravity 8, his facing kept.
Patches = {
  -- One impact on Rammus whatever the number of units hit (1 to 8): 207 of 207 hits of the same replays. The shipped script made one per unit.
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "PowerballHit.troy" }, Count = 1,
    Blocks = {} },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBApplyRoot", Where = { TargetVar = "Owner" }, Count = 1, Blocks = {
    { Function = "Matched" },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 80, OffsetAngle = 0, PositionVar = "HopTo" } },
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "HopTo", Speed = 150, Gravity = 8, MoveBackBy = 0, IdealDistance = 0,
        MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Target", EffectName = "PowerballHit.troy", Flags = 0,
        EffectIDVar = "A", FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SpecificTeamOnly = TEAM_UNKNOWN, SpecificUnitOnlyVar = "Owner",
        UseSpecificUnit = false, SendIfOnScreenOrDiscard = false, FacesTarget = false, FollowsGroundTilt = false,
        BindFlexToOwnerPAR = false, PersistsThroughReconnect = false } },
  } },
}
