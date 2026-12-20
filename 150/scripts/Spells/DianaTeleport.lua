-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunar Rush: Diana dashes to the target enemy and deals Effect2 (100/160/220) + Coefficient (0.6) ability power magic damage on
-- arrival. If the target was lit by Moonlight, the cooldown is refreshed and Moonlight leaves every enemy. The dash is
-- DianaTeleportMarker on Diana (Akali's Shadow Dance kick is the model). Dash speed: Riot's own 1.0.0.150 server (NA spectator replay
-- 97b41d48, 29/10/2012) sent six Lunar Rush dashes of 406 to 731 units at 2325-2627 units/s, faster for shorter dashes; their travel times
-- fit length / 2072 - 0.042 s within 5 ms (the same rule gives RiotZed's 4.17 range, 2040-3771). The speed sent is length / that time,
-- the time kept at 0.05 s or more. The constants are a fit to these six dashes, not a figure from Riot's data.
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Damage", Effect = 2 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "NextBuffVars", DestVar = "Damage" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "TargetPos", SrcVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Target", DestVar = "Distance" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Distance", SrcVar = "Distance" } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 2072, DestVar = "DashTime", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "DashTime", Src1Value = 0, Src2Value = 0.0417, DestVar = "DashTime", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "DashTime", Src1Value = 0, Src2Value = 0.05, DestVar = "DashTime", MathOp = MO_MAX } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Var = "DashTime", Src2Value = 0, DestVar = "DashSpeed", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "DashSpeed", Src1Value = 0, Src2Value = 2072, DestVarTable = "NextBuffVars", DestVar = "DashSpeed", MathOp = MO_MAX } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Target", BuffName = "DianaTeleportMarker", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
