-- NOT RETAIL. To the Skies!'s landing (1.0.0.150): InstanceVars.Level (Jayce's Q rank) and InstanceVars.LeapPoint (where the target of the leap
-- stood at the cast), set by JayceToTheSkies. See that file.
-- Everything within 275 of that point is hit, the target like the others, wherever Jayce himself stopped (180 short of it for a champion). Riot's
-- replays of 1.0.0.146 to 152 (none of 150 has this spell; Jayce has no change in the 151 and 152 notes), 151 enemies around the landings, 57 hit:
-- a circle on that point parts hit from missed with 9 or 10 exceptions at 265 to 280, one on Jayce with 35 at best, one on where the target stands
-- at the landing with 17 at best (at 320). A target that walked (up to 233 in the flight) is hit; ones that dashed off 599 or more are not.
-- The record's own CastRadiusSecondary, 225, is the client's targeting circle.
-- The landing effect is drawn where Jayce lands, on no unit, as Riot's 1.0.0.151 server sent it (replays of 151 games; Jayce has no change in 151).
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
BuffOnMoveEndBuildingBlocks = {
  -- Two stops at the landing, flags 2 then 3: Riot's 150/151 servers send both (63 of the 65 flat leaps of the replays).
  {Function = BBUnlockAnimation, Params = {OwnerVar = "Owner", Blend = false}},
  {Function = BBUnlockAnimation, Params = {OwnerVar = "Owner", Blend = true}},
  -- The reticle goes at the landing (65 of 65 in the 151 replays, 0.4 s after the cast).
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Reticle", EffectIDVarTable = "CharVars"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1, SpellName = "JayceToTheSkies", LevelVar = "Level", LevelVarTable = "InstanceVars"}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceToTheSkies"}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SlowPercent", Effect = 3, SpellName = "JayceToTheSkies", LevelVar = "Level", LevelVarTable = "InstanceVars"}},
  {Function = BBMath, Params = {Src1Var = "SlowPercent", Src1Value = 0, Src2Value = -100, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SlowTime", Effect = 5, SpellName = "JayceToTheSkies", LevelVar = "Level", LevelVarTable = "InstanceVars"}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
  {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "jayce_jump_land_skn1.troy", Flags = 0, FollowsGroundTilt = true, EffectIDVar = "Land",
      TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "jayce_jump_land.troy", Flags = 0, FollowsGroundTilt = true, EffectIDVar = "Land",
      TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "LeapPoint", CenterVarTable = "InstanceVars", Range = 275,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
      DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "JayceSlow", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "SlowTime",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  }},
  {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
}
