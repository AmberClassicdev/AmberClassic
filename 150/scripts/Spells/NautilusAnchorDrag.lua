-- Nautilus, Dredge Line (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- NautilusMinorKnockAway is hidden on the client, as Riot's 1.0.0.151 server sent it (26 of 26).
-- Nautilus throws his anchor in a line (NautilusAnchorDragMissile, Data*ExtraSpell1: extra slot 0) up to 1075.
-- The first enemy hit takes Effect1 + Coefficient * AP magic damage and Nautilus and the enemy are pulled together, meeting halfway. When
-- the anchor strikes terrain instead, Nautilus pulls himself to it and the spell's cooldown is cut by Effect3 % (release text).
-- The terrain is found here, before the throw: the line is walked in steps of 25 units and the anchor flies to the first point that is
-- not pathable (Reconstruction: the retail missile's own wall test is not known).
-- Presentation and pulls, from the 150 files and RiotZed's notes of Riot's 4.17 server (kit.nautilus.q-traffic, q-pull-traffic,
-- q-hold-traffic, q-animation-traffic), where the 150 stubs name the same buffs and effects: while the anchor flies Nautilus neither
-- moves nor attacks and holds the clip Spell1_idle (NautilusFacingFix carries both here); when it lands he plays Spell1_dash. On an enemy
-- the two are pulled to 75 units apart, at the point and the speeds fitted on Riot's 1.0.0.151 replays (NautilusAnchorDragMissile.lua); on
-- terrain Nautilus goes to the wall at 1600. The chain (nautilus_q_mis_tar_base.troy, from the anchor to his right hand) and the dust trail last for the pull, and
-- when it ends the enemy is thrown back a little (NautilusMinorKnockAway).
-- The throw has its own cast time, 0.25 s: Riot's 1.0.0.151 servers sent the missile's cast answer with that windup beside the spell's own
-- (74 of 74), the clip Spell1_idle 0.23 to 0.26 s after the cast and no hit before 0.33 s. Ours threw at the cast.
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  -- 1075 from his centre, not the 950 of CastRangeDisplayOverride, which only draws the indicator. Riot's replays before and after 1.0.0.150 agree
  -- (no 1.0.0.150 one has Nautilus) and no note of 1.0.0.146 to 152 names this range: throws that met nothing end 1074 to 1075 from him in
  -- 1.0.0.146 (3 of 3) and 1073 to 1077 in 1.0.0.151 and 152 (17 of 17); enemies are hooked 973 away in 146 and up to 1034 to 1090 in 151 and 152.
  { Function = BBSetVarInTable, Params = { DestVar = "Range", SrcValue = 1075 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Step", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Scanning", SrcValue = 1 } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorWall", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorHit", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorThrown", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBWhile, Params = { Src1Var = "Scanning", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Step", Src1Value = 0, Src2Value = 25, DestVar = "Step", MathOp = MO_ADD } },
    { Function = BBIf, Params = { Src1Var = "Step", Src2Var = "Range", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Step", SrcVar = "Range" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Scanning", SrcValue = 0 } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Step", OffsetAngle = 0,
        PositionVar = "EndPos" } },
    { Function = BBIsPathable, Params = { DestPosVar = "EndPos", ResultVar = "Open" } },
    { Function = BBIf, Params = { Src1Var = "Open", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Scanning", SrcValue = 0 } },
      { Function = BBSetVarInTable, Params = { DestVar = "AnchorWall", DestVarTable = "CharVars", SrcValue = 1 } },
    } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "AnchorEnd", DestVarTable = "CharVars", SrcVar = "EndPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "EndPos", EndPosVar = "EndPos",
      OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}
-- Nautilus's own pull (to the meeting point, or to the wall).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Destination", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Destination", SrcVar = "Destination", SrcVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBRequireVar, Params = { RequiredVar = "PullSpeed", RequiredVarTable = "InstanceVars" } },
  -- Unlocked, no blend: Riot's 1.0.0.151 servers send Spell1_dash with flags 0x80 only (34 of 34), then one stop at the end.
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell1_dash", TargetVar = "Owner", ScaleTime = 1.5, Lock = false, Blend = false, Loop = false } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Destination", Speed = 0, SpeedVar = "PullSpeed", SpeedVarTable = "InstanceVars", Gravity = 0, MoveBackBy = 0,
      MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION,
      IdealDistance = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  -- One stop without a clip name (flags 2): Riot's 1.0.0.151 server end the drag with that packet alone (33 of the 36 drags of the replays).
  { Function = BBUnlockAnimation, Params = { OwnerVar = "Owner", Blend = false } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Chain", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Dust", EffectIDVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Hooked", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "Victim", SrcVarTable = "InstanceVars" } },
    { Function = BBIf, Params = { Src1Var = "Victim", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Victim", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Victim", AttackerVar = "Owner", BuffName = "NautilusMinorKnockAway", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Stun, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
      } },
    } },
  } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}
BuffOnMoveEndBuildingBlocks = {
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}
