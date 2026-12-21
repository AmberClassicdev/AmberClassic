-- NOT RETAIL. Perseverance, 1.0.0.150. The globals are the 150 file's; the 1.0.0.132 character script (CharScriptGaren) still adds this buff.
-- The 150 client describes the passive as: "If Garen has not taken damage from monsters, towers or champions in the last 10 seconds, Garen
-- regenerates 0.5% of his maximum Health each second" (passive description), while the 1.0.0.145 notes say "Delay increased to 9 seconds
-- from 7" and "no longer deactivated when damaged by lane minions". Riot's 1.0.0.151 server (3 games) sends 9 as the delay of GarenPassive's
-- tooltip and puts GarenRecouperate1 back 9.0 to 10.0 s after the last such hit in some 100 cases: a 9 s timer looked at once a second, as
-- the 1.0.0.132 script's. This hidden buff runs it: damage above 0 from an enemy champion, turret or neutral monster starts GarenRecoupDebuff for 9 s and ends the regeneration (GarenRecouperate1); with
-- no GarenRecoupDebuff the regeneration comes back. Crowd control alone no longer resets it (the 1.0.0.132 scripts did; the 150 text names
-- damage only). It also gives Garen the 150 passive buff, GarenPassive, whose tooltip shows the numbers.
local Reset = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GarenRecoupDebuff", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 9, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GarenRecouperate1", ResetDuration = 0}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GarenPassive", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBExecutePeriodically, Params = {TimeBetweenExecutions = 1, TrackTimeVar = "LastCheck", TrackTimeVarTable = "InstanceVars",
    ExecuteImmediately = true}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "GarenRecoupDebuff"}, SubBlocks = {
      {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "GarenRecouperate1"}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GarenRecouperate1", BuffAddType = BUFF_RENEW_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
    }},
  }},
}
BuffOnPreDamageBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "DamageAmount", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Attacker", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM}, SubBlocks = {
      {Function = BBGetTeamID, Params = {TargetVar = "Attacker", DestVar = "AttackerTeam"}},
      {Function = BBIf, Params = {Src1Var = "Attacker", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = Reset},
      {Function = BBElseIf, Params = {Src1Var = "Attacker", CompareOp = CO_IS_TYPE_TURRET}, SubBlocks = Reset},
      {Function = BBElseIf, Params = {Src1Var = "AttackerTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL}, SubBlocks = Reset},
    }},
  }},
}
