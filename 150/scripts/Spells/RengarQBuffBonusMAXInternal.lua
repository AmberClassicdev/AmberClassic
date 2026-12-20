-- Rengar, Savagery: the attack waits here, with Ferocity (see RengarQ.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Bonus", SpellName = "RengarQ", Effect = 1, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "RengarQ", Effect = 2, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
      { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.01, DestVar = "EmpoweredRatio", MathOp = MO_MULTIPLY } },
      -- The plain hit adds Effect1 only; the share of his attack damage is the Ferocity bonus (1.0.0.150 tooltip).
      { Function = BBSetVarInTable, Params = { DestVar = "Ratio", SrcValue = 0 } },
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Speed", SpellName = "RengarQ", Effect = 5, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
      { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.01, DestVar = "Speed", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
      { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Ratio", SrcVar = "EmpoweredRatio" } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "RengarQMax_tar.troy", Flags = 0, EffectIDVar = "Fx",
        TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "RengarQ_tar.troy", Flags = 0, EffectIDVar = "Fx",
        TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Speed", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Value = 2, DestVar = "Speed",
            DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
      } },
      { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "AttackDamage" } },
      { Function = BBMath, Params = { Src1Var = "AttackDamage", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Extra", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Extra", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "Extra", MathOp = MO_ADD } },
      -- Riot's 1.0.0.151 server sends Savagery's hit as one basic-attack damage packet (887 casts read: one ApplyDamage of the attack
      -- type per hit, no second packet): the bonus is part of the attack's own damage.
      { Function = BBMath, Params = { Src1Var = "DamageAmount", Src2Var = "Extra", Src1Value = 0, Src2Value = 0, DestVar = "DamageAmount", MathOp = MO_ADD } },
      { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonusMAX", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
            TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonus", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
            TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuff" } },
      { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 1, PARType = PAR_OTHER } },
      } },
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
