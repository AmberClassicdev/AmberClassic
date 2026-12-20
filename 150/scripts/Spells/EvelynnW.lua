-- NOT RETAIL. Dark Frenzy's active, 1.0.0.150 (kit remade in 1.0.0.143; ignores unit collision since 1.0.0.146). The globals are the
-- 150 file's (its BuffName EvelynnWActive is the client's tooltip; the buff is this script, EvelynnW). Evelynn loses every slow and gains
-- EvelynnW Effect3 percent movement speed for Effect4 seconds, ghosted. The passive half is EvelynnWPassive.lua; the cooldown reset on a
-- champion takedown is in EvelynnPassive.lua.
-- EvelynnW is Instacast in the 150 record, so the client plays no cast clip of its own: the server plays Spell2 (Evelynn_Spell2 in the
-- 150 Animations.list), as RiotZed's 4.17 traffic shows its server doing. Not locked, so she runs on at once. evelynn_w_cas.troy is the
-- cast effect the 150 file preloads; the haste glow Evelynn_W_active_buf.troy is the file's AutoBuffActivateEffect, drawn by the client.
SelfExecuteBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Spell2", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_cas.troy", Flags = 0, EffectIDVar = "Cast",
    TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellBuffRemoveType, Params = {TargetVar = "Owner", Type = BUFF_Slow}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Haste", Effect = 3}},
  {Function = BBMath, Params = {Src1Var = "Haste", Src1Value = 0, Src2Value = 100, DestVar = "MoveSpeed", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "HasteTime", Effect = 4}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnW", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Haste, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "HasteTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeed", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeed", DeltaVarTable = "InstanceVars",
    Delta = 0}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetGhosted}},
}
