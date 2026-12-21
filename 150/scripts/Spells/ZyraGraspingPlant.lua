-- Zyra, Vine Lasher: the plant's buff, on the plant, cast by Zyra (see ZyraQFissure.lua and ZyraGraspingRoots.lua). NOT RETAIL: written for
-- Amberline. The plant lives 10 seconds, takes 1 damage from any hit, and shoots the closest visible enemy in reach once a second (its
-- Data*Spell1, cast from the plant), half as fast again inside Stranglethorns (ZyraPlantEnrage). Its reach, 250, is a melee reach chosen here (RiotZed reads the plant's AttackRange plus 65).
-- Reconstruction (release notes and RiotZed 4.17, MIT): the 10 s life, one damage per hit, the shot each second.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
BuffName = nil
-- Birth effects: the names the 1.0.0.150 stubs preload (the spawn voice on the bone "root").
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "zyra_E_plant_birth_hellvine.troy", Flags = 0, EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "zyra_E_plant_birth.troy", Flags = 0, EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "Zyra_plant_spawn_vo_lasher.troy", Flags = 0, EffectIDVar = "VoiceFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "LastShot", DestVarTable = "InstanceVars", SrcValue = -10 } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "DamageAmount", Value2 = 1, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DamageAmount", Value2 = 9000, CompareOp = CO_LESS_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcValue = 1 } },
    } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Period", SrcValue = 1 } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Attacker", BuffName = "ZyraPlantEnrage" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Period", SrcValue = 0.667 } },
  } },
  { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "LastShot", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Since",
      MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "Since", Src2Var = "Period", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 250 } },
    { Function = BBForNClosestVisibleUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
      { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "UnitPos" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "UnitPos", EndPosVar = "UnitPos",
          OverrideCastPosition = false, SlotNumber = 0, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
          FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
      { Function = BBSetVarInTable, Params = { DestVar = "LastShot", DestVarTable = "InstanceVars", SrcVar = "Now" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  -- Riot kills the birth effect when the plant expires (replays: 35 of 35 / 12 of 12 killed, ~10 s after it).
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars", EffectIDVarTable = "InstanceVars" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", TargetVar = "Owner", Damage = 9999, DamageType = TRUE_DAMAGE,
      SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 1 } },
}
