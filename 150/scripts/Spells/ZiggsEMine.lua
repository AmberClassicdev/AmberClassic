-- Ziggs, Hexplosive Minefield: one lying mine, a buff on its placemarker (see ZiggsE.lua). NOT RETAIL: written for Amberline.
-- Riot's 1.0.0.151 traffic (118 fields, 624 units hit): a mine bursts when an enemy's centre is within 135 of it (champions and
-- minions alike, the farthest at 135), never on the update that shows it but from the next one (0.26 s after its body), and hits every enemy
-- within that range (a unit in range was left out 32 times, each a minion an earlier mine of the same frame had hit). ZiggsE_tar goes out
-- on each unit hit first, then the mine's own ZiggsEMine. The wiki of 13 November 2012 gives "Diameter of Activation 150", which the traffic
-- contradicts. A target that a mine of Ziggs's hit in the last Effect3 seconds (the field's lifetime) carries
-- ZiggsESubsequent and takes 40 % (V1.0.0.135).
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it.
-- The lying mine of Mad Scientist Ziggs (skin 1) is ZiggsE_Mis_Small_scientist, with the _red one for the other team, and Major Ziggs's
-- (skin 2, ziggs_general.skn) is ZiggsE_Mis_Small_general: names preloaded by the 150 ZiggsEMine stub. Reconstruction: that the _red one
-- is the other team's view (its name; the base mine has a single file).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Spot" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Spent", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Body", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Body2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark1", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark2", EffectIDVarTable = "InstanceVars" } },
}
-- One enemy caught by the burst.
local Hit = {
  { Function = BBSetVarInTable, Params = { DestVar = "Spent", DestVarTable = "InstanceVars", SrcValue = 1 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZiggsE", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZiggsE", DataField = "Coefficient" } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", AttackerVar = "Attacker", BuffName = "ZiggsESubsequent" }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 0.4, DestVar = "Damage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.4, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsE_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "ZiggsE", Effect = 2, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "SlowTime", SpellName = "ZiggsE", Effect = 4, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "ZiggsESlow",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "SlowTime", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Window", SpellName = "ZiggsE", Effect = 3, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "ZiggsESubsequent",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Window", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
-- The burst itself, once the units are hit.
local Boom = {
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsEMine_pool.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsEMine.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}
-- Riot's 151 traffic (118 fields): the lying mine's body and its ring appear 0 to 0.24 s after the mine lands (0.30 to 0.54 s after the
-- ZiggsE3 missile), the ring 0 to 0.03 s after the body, on the server's quarter-second pass; ZiggsE2's end is 0.52, 0.78 or 1.04 s after
-- the body. So they are drawn by the mine buff's first update, not at its add.
local Body = {
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_mis_small_pool.troy", Flags = 0,
        EffectIDVar = "Body", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "ZiggsSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_Mis_Small_general.troy", Flags = 0,
        EffectIDVar = "Body", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "ZiggsSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_Mis_Small_scientist.troy",
        EffectNameForOtherTeam = "ZiggsE_Mis_Small_scientist_red.troy", EffectID2Var = "Body2", EffectID2VarTable = "InstanceVars", Flags = 0,
        EffectIDVar = "Body", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_Mis_Small.troy", Flags = 0,
        EffectIDVar = "Body", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Spot", EffectName = "ZiggsE_green.troy",
      EffectNameForOtherTeam = "ZiggsE_red.troy", Flags = 0, EffectIDVar = "Mark1", EffectIDVarTable = "InstanceVars", EffectID2Var = "Mark2",
      EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
      SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Spot" } },
  { Function = BBIf, Params = { Src1Var = "Shown", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = Body },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Spot", Range = 135,
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = Hit },
    { Function = BBIf, Params = { Src1Var = "Spent", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Boom },
  } },
}
