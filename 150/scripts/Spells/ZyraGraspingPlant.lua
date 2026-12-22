-- Zyra, Vine Lasher: the plant's buff, on the plant, cast by Zyra (see ZyraQFissure.lua and ZyraGraspingRoots.lua). NOT RETAIL: written for
-- Amberline. The plant lives 10 seconds, takes 1 damage from any hit, and shoots the closest visible enemy in reach, half as fast again
-- inside Stranglethorns (ZyraPlantEnrage). Its reach, 400: the farthest unit a lasher of Riot's replays struck stood 395 away.
-- Reconstruction (release notes and RiotZed 4.17, MIT): the 10 s life, one damage per hit.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
BuffName = nil
-- Birth effects as Riot's server sends them (replays 1.0.0.150 to 152): the burst on the ground, bound to no unit (192 of 192), and the voice on
-- Zyra herself, not on the plant (170 of 170; the thorn spitter's is on the plant). Wildfire Zyra's vines have the spitter's burst
-- (zyra_plant_birth_hellvine, 39 of 39), never zyra_E_plant_birth_hellvine.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_plant_birth_hellvine.troy", Flags = 0, EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_E_plant_birth.troy", Flags = 0, EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Attacker", BoneName = "root", EffectName = "Zyra_plant_spawn_vo_lasher.troy", Flags = 0, EffectIDVar = "VoiceFx",
      TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "LastShot", DestVarTable = "InstanceVars", SrcValue = -10 } },
  -- Slots of the plant's record: 0 and 1 its two attacks, 2 and 3 the same for Wildfire Zyra. Riot's plants draw between the two (68 % and
  -- 32 %, no order found); no script native draws a number here, so every third lash is the second attack.
  { Function = BBSetVarInTable, Params = { DestVar = "Shots", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "FirstSlot", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "FirstSlot", DestVarTable = "InstanceVars", SrcValue = 2 } },
  } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "DamageAmount", Value2 = 1, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DamageAmount", Value2 = 9000, CompareOp = CO_LESS_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcValue = 1 } },
    } },
  } },
}
-- Riot's replays (5 games of 1.0.0.150-152 with a Zyra, 287 plants, 826 shots): a shot every 1.30 s, 1.04 s enraged (5 and 4 of the 0.26 s
-- update passes: 1.25 s, and 1.25 / 1.5), sent as an ordinary cast with its 0.25 s windup, and no FaceDirection with it: the client
-- turns the plant to its target from the cast.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Period", SrcValue = 1.25 } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Attacker", BuffName = "ZyraPlantEnrage" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Period", SrcValue = 0.833 } },
  } },
  { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "LastShot", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Since",
      MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "Since", Src2Var = "Period", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 400 } },
    { Function = BBForNClosestVisibleUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Slot", SrcVar = "FirstSlot", SrcVarTable = "InstanceVars" } },
      { Function = BBMath, Params = { Src1Var = "Shots", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Shots", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
      { Function = BBIf, Params = { Src1Var = "Shots", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Slot", Src1Value = 0, Src2Value = 1, DestVar = "Slot", MathOp = MO_ADD } },
        { Function = BBSetVarInTable, Params = { DestVar = "Shots", DestVarTable = "InstanceVars", SrcValue = 0 } },
      } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "UnitPos", EndPosVar = "UnitPos",
          OverrideCastPosition = false, SlotNumber = 0, SlotNumberVar = "Slot", SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
          FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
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
