-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonsilver Blade, the passive buff: +20% attack speed. The every-third-strike cleave is in CharScriptDiana. The 20% is the
-- champion's published passive (wiki, Diana's release text); the 150 record of DianaPassive holds no number for it.
-- The 150 DianaPassive script preloads Moonfall's precast effect (diana_e_precas.troy, _valkyrie for skin 1): it is created here as
-- the cast of DianaVortex starts.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0.2 } },
}
BuffOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "dianavortex", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DianaSkin" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_e_precas_valkyrie.troy", BindObjectVar = "Owner", PosVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_e_precas.troy", BindObjectVar = "Owner", PosVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
  } },
}
-- Moonsilver Blade's tooltip (the 150 client fills it from the script; Riot's 1.0.0.150/151 replays, Diana's own buff slot 0): @f1@ =
-- the cleave's base by level (20 to 290, CharScriptDiana's table), @f2@ = 0.6 ability power (Riot's series jumps by 24 for 40 ability
-- power, 12 for 20), @f3@ = the attack speed, 20. Without these writes the client shows 0.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "CleaveBase", ValueVarTable = "CharVars", Index = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Value = 0.6, MathOp = MO_MULTIPLY, DestVar = "CleaveBonus" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "CleaveBonus", Index = 2 } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 20, Index = 3 } },
  -- The strikes lapse: a one-second pass drops them, and DianaArcReady, once the last strike is old enough. Riot's 1.0.0.150/151 replays:
  -- 113 removals of DianaArcReady without a strike, on one-second marks of the game, 3.27 to 4.30 s after her last hit, evenly spread, so the
  -- pass looks for 3.25 s (choice: the smallest value that gives that spread); the next swing is then the first strike again (slot 0x40).
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastStrikeCheck", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Strikes", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
      { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "LastStrike", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "SinceStrike" } },
      { Function = BBIf, Params = { Src1Var = "SinceStrike", Value2 = 3.25, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "Strikes", SrcValue = 0 } },
        { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Slot1 = 0, CritSlot = 0 } },
        { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaArcReady", ResetDuration = 0 } },
      } },
    } },
  } },
  -- Her run. Riot's servers (21 replays, one of 1.0.0.150, skins 0 and 1), within one pass (0 to 0.26 s) of the change: while a buff of type
  -- Slow is on her, Run is replaced by Run_slow_back if an enemy champion her team sees is behind her within 1400, else by Run_slow (577 of
  -- 591 moments agree); without a slow it is Run_fast from 390 movement speed (still the plain run at 384.8). Riot also set Run_haste
  -- four times, for a reason the replays do not show: left out.
  { Function = BBIfHasBuffOfType, Params = { TargetVar = "Owner", BuffType = BUFF_Slow }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Seen", SrcValue = 0 } },
    { Function = BBForNClosestVisibleUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 1400, Flags = "AffectEnemies AffectHeroes ",
        IteratorVar = "Unit", InclusiveBuffFilter = true, MaximumUnitsToPick = 10 }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Unit", CompareOp = CO_IS_TARGET_BEHIND_ME }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Seen", SrcValue = 1 } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Seen", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 4, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 4 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run_slow_back", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run_slow", OwnerVar = "Owner" } },
      } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 390, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run_fast", OwnerVar = "Owner" } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
        { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
      } },
    } },
  } },
}
