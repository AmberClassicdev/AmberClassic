-- NOT RETAIL. The reel of Vilemaw's Vortex (TT_SpiderbossVortex adds it; 1.0.0.150, the new Twisted Treeline): the unit is stunned and pulled
-- to Vilemaw for the whole buff, the record's ChannelDuration (1.4 s), under the web beam the stub preloads (tt_spider_webreel_beam.troy).
-- Reconstruction: the pull ends against Vilemaw's body (its centre less the two bodies' radii) and lasts the channel whatever its length
-- (BBMove IdealDistance: the record's CastRange, travelled in ChannelDuration), as Darius's Apprehend pull is written here (DariusAxeGrabCone).
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "tt_spider_webreel_beam.troy", BindObjectVar = "Attacker", TargetObjectVar = "Owner", BoneName = "",
      Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
      FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Beam", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", SpellName = "TT_SpiderbossVortex", DataField = "CastRange" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reel", SpellName = "TT_SpiderbossVortex", DataField = "ChannelDuration" } },
  { Function = BBMath, Params = { Src1Var = "Range", Src2Var = "Reel", Src1Value = 0, Src2Value = 0, DestVar = "Speed", MathOp = MO_DIVIDE } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "LandPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Centre", ObjectVar = "Owner", PointVar = "LandPos" } },
  { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Owner", ObjectVar2 = "Attacker" } },
  { Function = BBMath, Params = { Src1Var = "Centre", Src2Var = "Gap", Src1Value = 0, Src2Value = 0, DestVar = "Bodies", MathOp = MO_SUBTRACT } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "LandPos", Speed = 0, SpeedVar = "Speed", Gravity = 0, IdealDistance = 0,
      IdealDistanceVar = "Range", MoveBackBy = 0, MoveBackByVar = "Bodies", MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER,
      MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Beam", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanCast, TargetVar = "Owner", SrcValue = true } },
}
