-- Rengar, Unseen Predator: the leap (see RengarNewPassive.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The 1.0.0.150 stub of this name preloads Rengar_LeapStart, Rengar_LeapSound and Rengar_LeapEnd; the leap clip of his model is Spell5.
BuffName = nil
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Landing", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  -- Riot's server (1.0.0.151 replays, 137 leaps): Spell5, then Rengar_LeapSound on him in the same frame, Rengar_LeapStart (grass
  -- thrown up) beside it only on a leap out of the brush (77 of 137; none from the stealth of Thrill of the Hunt).
  -- The clip's playback time, as Riot's server sent it with Spell5 (the float of its 0xAD, 242 leaps): a straight line of the leap's time
  -- (length / speed) for each gravity band, 0.2-0.9 s for leaps of 0.15-0.46 s (fits: 150 and 75 and 65 within 0.003 s, 60 and 55 within
  -- 0.09 s, 0.9 flat for the longest). Sent as 0 before, the clip played at its own length and looked slow and wrong (Discord report of 21
  -- December 2026: "Leap animation looks weird and its too slow").
  { Function = BBSetVarInTable, Params = { DestVar = "LandingPos", SrcVar = "Landing", SrcVarTable = "InstanceVars" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "LandingPos", DestVar = "Length" } },
  { Function = BBIf, Params = { Src1Var = "Length", Value2 = 238, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Length", Src1Value = 0, Src2Value = 0.00083, DestVar = "ClipTime", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "ClipTime", Src1Value = 0, Src2Value = 0.073, DestVar = "ClipTime", MathOp = MO_ADD } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 363, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Length", Src1Value = 0, Src2Value = 0.000944, DestVar = "ClipTime", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "ClipTime", Src1Value = 0, Src2Value = 0.072, DestVar = "ClipTime", MathOp = MO_ADD } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 449, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Length", Src1Value = 0, Src2Value = 0.001048, DestVar = "ClipTime", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "ClipTime", Src1Value = 0, Src2Value = 0.079, DestVar = "ClipTime", MathOp = MO_ADD } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 556, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Length", Src1Value = 0, Src2Value = 0.001092, DestVar = "ClipTime", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "ClipTime", Src1Value = 0, Src2Value = 0.092, DestVar = "ClipTime", MathOp = MO_ADD } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 700, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Length", Src1Value = 0, Src2Value = 0.001162, DestVar = "ClipTime", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "ClipTime", Src1Value = 0, Src2Value = 0.105, DestVar = "ClipTime", MathOp = MO_ADD } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "ClipTime", SrcValue = 0.9 } },
  } },
  -- The leap is an attack start for Savagery's clips (RengarManager.lua): the last swing's swap goes before Spell5, and with RengarQBuff on him
  -- the long clip is set after it (Riot: 34 of 34 such leaps, always Spell1_Long, the leap being longer than 50).
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack2", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack3", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Crit", OwnerVar = "Owner" } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell5", TargetVar = "Owner", ScaleTime = 0, ScaleTimeVar = "ClipTime", Loop = false, Blend = false, Lock = false } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuff" }, SubBlocks = {
    { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
    { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack2", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
    { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack3", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
    { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Crit", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "Rengar_LeapSound.troy", Flags = 0, EffectIDVar = "SoundFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBIf, Params = { Src1Var = "FromBrush", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "Rengar_LeapStart.troy", Flags = 0, EffectIDVar = "StartFx",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  -- The arc: Riot's 1.0.0.151 server sent this leap with a speed and a gravity that go by its length (248 leaps of the replays,
  -- WaypointGroupWithSpeed 0x61; Rengar's leap has no arc change in the 151 notes). Gravity by leap length: 150 for 222-252 (7 leaps),
  -- 75 for 225-382 (34), 65 for 344-481 (36), 60 for 417-584 (46), 55 for 528-665 (121), 50 for 731-783 (4); the bands overlap, the
  -- edges below are the middles of the overlaps (700 lies in a gap without a leap). The speed is the median of each band: 1478, 1511,
  -- 1502, 1474, 1569, 1698. Before, the bands were those of RiotZed's 4.17 traffic (1600/75 under 400, 1500/65, 1470/60, 1675/55 under
  -- 750, 1880/50). IdealDistance 0: the speed is the speed.
  { Function = BBIf, Params = { Src1Var = "Length", Value2 = 238, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1478, Gravity = 150,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 363, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1511, Gravity = 75,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 449, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1502, Gravity = 65,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 556, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1474, Gravity = 60,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Length", Value2 = 700, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1569, Gravity = 55,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "Landing", TargetVarTable = "InstanceVars", Speed = 1698, Gravity = 50,
        MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = POSTPONE_CURRENT_ORDER,
        MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0 } },
  } },
}
-- The landing, as Riot's server (1.0.0.151 replays, 124 landings): Rengar_LeapEnd on the ground where he lands, bound to nothing, and
-- BloodSlash.troy on the leap's target (123 of 124; the 1.0.0.150 stub preloads bloodslash).
-- The leap is his attack: Riot's server dealt the attack's damage (0x62 with the attack bit) to the target as he landed, with no attack
-- packet before it (230 of 247 leaps; in 15 an attack packet came first), and his next attack started from that hit. BBLeapAttack150
-- (an Amberline native) lands that swing at once. Before, he landed and then swung, a whole windup later (Discord report of 20 December
-- 2026: "Passive Jump doesnt count as a Autoattack").
BuffOnMoveEndBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Here", EffectName = "Rengar_LeapEnd.troy", Flags = 0, EffectIDVar = "EndFx",
      TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "Prey", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Prey", EffectName = "BloodSlash.troy", Flags = 0, EffectIDVar = "SlashFx",
        TargetObjectVar = "Prey", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBLeapAttack150, Params = { AttackerVar = "Owner", TargetVar = "Prey" } },
  } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}
