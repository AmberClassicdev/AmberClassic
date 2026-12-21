-- NOT RETAIL. Bonetooth Necklace (1.0.0.150), Rengar's item. +2 attack damage per level. UNIQUE Passive: a champion kill or assist gives
-- a trophy, a death takes one away. 3 trophies: +10 armor penetration, +5 % cooldown reduction. 6: +25 movement speed. 9: Rengar's leap
-- gains 150 range. 14: Thrill of the Hunt lasts 3 s longer, and the first ability he uses during it gives 1 more Ferocity.
-- Numbers: the item description of the 1.0.0.150 client (fontconfig_en_US 0.0.0.112, items 3166-3171); the 2 per level is the
-- V1.0.0.150 change (wiki patch history: from 10 + 2 per level).
-- The trophies live in this item's InstanceVars and are mirrored as stacks of RengarTrophyStacks on Rengar, which his scripts read
-- (RengarNewPassive for the leap, RengarR and CharScriptRengar for the 14-trophy bonus). Once Rengar has won the hunt against Kha'Zix
-- (KhazixHuntVictoryR, from the Kha'Zix scripts), he has every bonus, as Head of Kha'Zix (3175) gives.
-- Not done: the retail item changes into 3167-3171 and 3175 as the trophies grow (other icons, same text); here the item stays 3166.
-- Rengar's trophy lines: the 1.0.0.150 stub RengarTrophy6Check preloads rengar_vo_trophy4.troy and RengarTrophy9Bonus rengar_vo_trophy5.troy,
-- played on Rengar when the count reaches 6 and 9 (their stubs' names; never while he is dead, V1.0.0.147b: "Rengar can no longer speak his
-- VO lines when he is dead"). RengarTrophy also preloads rengar_vo_trophy1-3; nothing tells at which count they play, so they are not sent.
OnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Trophies", DestVarTable = "InstanceVars", SrcValue = 0 } },
  -- UpdateSelfBuffStats can run before the first UpdateSelfBuffActions, which writes the real value.
  { Function = BBSetVarInTable, Params = { DestVar = "Effective", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
ItemOnKillBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Trophies",
        DestVarTable = "InstanceVars", MathOp = MO_ADD } },
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBIf, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "rengar_vo_trophy4.troy", Flags = 0, EffectIDVar = "Line",
            TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
            FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBIf, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Value2 = 9, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "rengar_vo_trophy5.troy", Flags = 0, EffectIDVar = "Line",
            TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
            FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
  } },
}
ItemOnAssistBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Trophies",
      DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "rengar_vo_trophy4.troy", Flags = 0, EffectIDVar = "Line",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
          FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBIf, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Value2 = 9, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "rengar_vo_trophy5.troy", Flags = 0, EffectIDVar = "Line",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
          FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
}
ItemOnDeathBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Trophies",
      DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "Trophies", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Trophies",
      DestVarTable = "InstanceVars", MathOp = MO_MAX } },
}
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "LastSync", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Effective", SrcVar = "Trophies", SrcVarTable = "InstanceVars" } },
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "KhazixHuntVictoryR", DestVar = "Victory" } },
    { Function = BBIf, Params = { Src1Var = "Victory", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Effective", Src1Value = 0, Src2Value = 14, DestVar = "Effective", MathOp = MO_MAX } },
    } },
    { Function = BBSetVarInTable, Params = { DestVar = "Effective", DestVarTable = "InstanceVars", SrcVar = "Effective" } },
    { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "RengarTrophyStacks", DestVar = "Shown" } },
    { Function = BBIf, Params = { Src1Var = "Shown", Src2Var = "Effective", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarTrophyStacks", NumStacks = 100 } },
      { Function = BBIf, Params = { Src1Var = "Effective", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarTrophyStacks",
            BuffAddType = BUFF_STACKS_AND_RENEWS, StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 100, NumberOfStacks = 0,
            NumberOfStacksVar = "Effective", Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
            IsHiddenOnClient = false } },
      } },
    } },
  } },
}
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 2, DestVar = "Damage", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", DeltaVar = "Damage", Delta = 0 } },
  { Function = BBIf, Params = { Src1Var = "Effective", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIncStat, Params = { Stat = IncFlatArmorPenetrationMod, TargetVar = "Owner", Delta = 10 } },
    { Function = BBIncStat, Params = { Stat = IncPercentCooldownMod, TargetVar = "Owner", Delta = -0.05 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Effective", Src1VarTable = "InstanceVars", Value2 = 6, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIncStat, Params = { Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", Delta = 25 } },
  } },
}
OnDeactivateBuildingBlocks = {
  { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarTrophyStacks", NumStacks = 100 } },
}
