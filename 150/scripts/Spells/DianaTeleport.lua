-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunar Rush: Diana dashes to the target enemy and deals Effect2 (100/160/220) + Coefficient (0.6) ability power magic damage on
-- arrival. If the target was lit by Moonlight, the cooldown is refreshed and Moonlight leaves every enemy. The dash is
-- DianaTeleportMarker on Diana (Akali's Shadow Dance kick is the model). Dash speed: Akali's, 1600 + move speed, with the gap to the target
-- as the ideal distance (BBMove sends speed x (2 - gap / travel), BbNativeHandlers.IdealSpeed). Riot's own 1.0.0.150/151 servers (81 replays,
-- move speed from the 0xC1 replication before each dash) sent Lunar Rush at (1600 + move speed) x (travel + c) / travel with c 128-133 on
-- champions (65 + 65), 107-114 on minions and 145-178 on the large monsters, over 300 to 650 units. The 1600 is Akali's, not a figure
-- from Riot's Diana script (the 150 client ships none).
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "diana_r_cas.troy", BindObjectVar = "Owner", PosVar = "Owner", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "CastFx", EffectIDVarTable = "NextBuffVars" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Damage", Effect = 2 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "NextBuffVars", DestVar = "Damage" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "TargetPos", SrcVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Target", DestVar = "Distance" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Distance", SrcVar = "Distance" } },
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MoveSpeed" } },
  { Function = BBMath, Params = { Src1Var = "MoveSpeed", Src1Value = 0, Src2Value = 1600, DestVarTable = "NextBuffVars", DestVar = "DashSpeed", MathOp = MO_ADD } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Target", BuffName = "DianaTeleportMarker", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
