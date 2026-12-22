-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Wicked Blades' bleed: InstanceVars.TickDamage physical damage four times, from Draven (Attacker). The clock is Riot's (150/151 spectator
-- replays, bleeds that ran undisturbed: ticks at 1.04-1.27, 1.81-2.05, 2.85-3.07 and 3.62-3.85 s after the add, and the buff, sent with
-- 4 s, is removed with the fourth tick). On the holder's 0.26 s pass that spacing (0.78, 1.04, 0.78) is a period of 0.9 s that keeps its
-- due line; 1 s would give three ticks. Source for the numbers:
-- a guide written at Draven's release (teamliquid.net, "Champion: Draven", June 2012): critical strikes deal 30 + 4 per level bonus physical
-- damage over 4 seconds; the 150 record's Effect1/Effect2 (80-320, 10-26) do not match any 2012 description and are not used.
-- One bleed at a time: a new one takes the running one's place in the same frame (Riot's 1.0.0.149 and 1.0.0.151 replays: 795 adds, never two at
-- once) and spreads the damage not yet dealt over its own four ticks (1.0.0.149, Teemo: 8 and 8 dealt, then four ticks of 12 = 8 + 2 x 8 / 4).
-- The running bleed leaves what it still owed on the victim, with the time; the new one takes it only in that same frame, so a bleed that
-- ended by itself or with the victim's death leaves nothing.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TickDamage", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "WickedBladesLeftAt", Src1VarTable = "CharVars", Src2Var = "Now", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "WickedBladesLeft", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 4, DestVar = "Share", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "TickDamage", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Share", Src2Value = 0, DestVar = "TickDamage", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Ticks", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_passive_trail.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBMath, Params = { Src1Value = 4, Src2Var = "Ticks", Src2VarTable = "InstanceVars", Src2Value = 0, DestVar = "TicksLeft", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "TicksLeft", Src1Value = 0, Src2Var = "TickDamage", Src2VarTable = "InstanceVars", Src2Value = 0, DestVar = "WickedBladesLeft", DestVarTable = "CharVars", MathOp = MO_MULTIPLY } },
  { Function = BBGetGameTime, Params = { SecondsVar = "WickedBladesLeftAt", SecondsVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastTimeExecuted", ExecuteImmediately = false, TimeBetweenExecutions = 0.9 }, SubBlocks = {
    { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "TickDamage", DamageVarTable = "InstanceVars", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBMath, Params = { Src1Var = "Ticks", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Ticks", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
    { Function = BBIf, Params = { Src1Var = "Ticks", Src1VarTable = "InstanceVars", Value2 = 4, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
