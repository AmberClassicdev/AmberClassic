-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunar Rush: Diana dashes to the target enemy and deals Effect2 (100/160/220) + Coefficient (0.6) ability power magic damage on
-- arrival. If the target was lit by Moonlight, the cooldown is refreshed and Moonlight leaves every enemy. The dash is
-- DianaTeleportMarker on Diana (Akali's Shadow Dance kick is the model). Dash speed: Riot's 1.0.0.150/151 servers sent 285 Lunar Rush
-- dashes in the replays (WaypointGroupWithSpeed 0x61), faster for shorter dashes: median 2353 units/s for 700-749 units, 2775 for 300-349,
-- 3071 for 200-249, about 3450 under 150. Their travel times fit (length - 83) / 2083 s (medians per 50 units, from 200 units up, within
-- 6 ms), and 0.02 s for the shortest. The speed sent is length / that time. The constants are a fit to these dashes, not a figure from
-- Riot's data. The length is centre to centre and is also the move's IdealDistance, so BBMove does not rescale the speed: before, the
-- time was computed from the gap between the bodies and the move rescaled it again, and the dash took half of Riot's time (0.06 s for
-- 334 units where Riot takes 0.12 s).
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Damage", Effect = 2 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "NextBuffVars", DestVar = "Damage" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "TargetPos", SrcVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Distance", SrcVar = "Distance" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 83, DestVar = "DashTime", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "DashTime", Src1Value = 0, Src2Value = 2083, DestVar = "DashTime", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "DashTime", Src1Value = 0, Src2Value = 0.02, DestVar = "DashTime", MathOp = MO_MAX } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Var = "DashTime", Src2Value = 0, DestVar = "DashSpeed", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "DashSpeed", Src1Value = 0, Src2Value = 2072, DestVarTable = "NextBuffVars", DestVar = "DashSpeed", MathOp = MO_MAX } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Target", BuffName = "DianaTeleportMarker", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
