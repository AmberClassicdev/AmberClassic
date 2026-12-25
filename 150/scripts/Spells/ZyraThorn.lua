-- Zyra, Thorn Spitter: the plant's buff, on the plant, cast by Zyra (see ZyraQFissure.lua and ZyraGraspingRoots.lua). NOT RETAIL: written for
-- Amberline. The plant lives 10 seconds, takes a set amount from each hit (BuffOnPreDamage), and shoots the closest visible enemy
-- in reach, half as fast again inside Stranglethorns (ZyraPlantEnrage). Its reach is its missile's CastRange.
-- Reconstruction (release notes and RiotZed 4.17, MIT): the 10 s life.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
BuffName = nil
-- Birth effects: the names the 1.0.0.150 stubs preload (the spawn voice on the bone "root").
-- The burst is on the ground, bound to no unit, as Riot's server sends it (61 of 61); the voice on the plant (92 of 92).
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_plant_birth_hellvine.troy", Flags = 0, EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_plant_birth.troy", Flags = 0, EffectIDVar = "BirthFx", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "Zyra_plant_spawn_vo_spitter.troy", Flags = 0, EffectIDVar = "VoiceFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "LastShot", DestVarTable = "InstanceVars", SrcValue = -10 } },
  -- Slots of the plant's record: 0 the thorn, 1 the thorn it is born with, 2 and 3 the same for Wildfire Zyra.
  { Function = BBSetVarInTable, Params = { DestVar = "FirstSlot", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "FirstSlot", DestVarTable = "InstanceVars", SrcValue = 2 } },
  } },
  -- Born with an enemy champion in reach it throws a thorn at once, a bare missile (ZyraThornPlantMissileOnSpawn), and plays Attack1 instead of
  -- coming up (replays: 35 plants of 35); the next shot is a full period later. Without one it comes up out of the seed ("up", 23 of 23).
  { Function = BBSetVarInTable, Params = { DestVar = "BornShooting", SrcValue = 0 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reach", SpellName = "ZyraThornPlantMissile", DataField = "CastRange" } },
  { Function = BBForNClosestVisibleUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "BornShooting", SrcValue = 1 } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "UnitPos", EndPosVar = "UnitPos",
        OverrideCastPosition = false, SlotNumber = 1, SlotNumberVar = "FirstSlot", SlotNumberVarTable = "InstanceVars", SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
        FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    { Function = BBPlayAnimation, Params = { AnimationName = "Attack1", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBSetVarInTable, Params = { DestVar = "LastShot", DestVarTable = "InstanceVars", SrcVar = "Now" } },
  } },
  { Function = BBIf, Params = { Src1Var = "BornShooting", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "up", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
}
-- What a hit takes from the plant's 6 health, as Riot's server took it (5 games of 1.0.0.150-152 with a Zyra, 287 plants; the 1.0.0.150 one,
-- f71e8496, shows each of these but the monster's): a tower's shot is not cut down and kills it (35 plants of 35 dead within 1.1 s of the only
-- shot, 15 of them at 6 health with no other attacker), a champion's basic attack takes 2, a minion's or a monster's 1, a spell on one target 4,
-- a spell that hits an area 1.5 (each tick of it too), an on-hit effect or a tick of Sunfire Cape 0.5. It is a limit: a smaller hit is dealt as
-- it is. The wiki of the time says the same: "three basic attacks or a single target spell and one basic attack". No replay shows a
-- DAMAGESOURCE_SPELLPERSIST or DAMAGESOURCE_RAW hit: they keep the 1 of before (Reconstruction). 9000 and more is the plant's own end.
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DamageAmount", Value2 = 9000, CompareOp = CO_LESS_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 0.5 } },
      { Function = BBIf, Params = { Value1 = DAMAGESOURCE_ATTACK, CompareOp = CO_DAMAGE_SOURCETYPE_IS }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 1 } },
        { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 2 } },
        } },
      } },
      { Function = BBElseIf, Params = { Value1 = DAMAGESOURCE_SPELL, CompareOp = CO_DAMAGE_SOURCETYPE_IS }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 4 } },
      } },
      { Function = BBElseIf, Params = { Value1 = DAMAGESOURCE_SPELLAOE, CompareOp = CO_DAMAGE_SOURCETYPE_IS }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 1.5 } },
      } },
      { Function = BBElseIf, Params = { Value1 = DAMAGESOURCE_SPELLPERSIST, CompareOp = CO_DAMAGE_SOURCETYPE_IS }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 1 } },
      } },
      { Function = BBElseIf, Params = { Value1 = DAMAGESOURCE_RAW, CompareOp = CO_DAMAGE_SOURCETYPE_IS }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Most", SrcValue = 1 } },
      } },
      { Function = BBIf, Params = { Src1Var = "DamageAmount", Src2Var = "Most", CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcVar = "Most" } },
      } },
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
    { Function = BBGetSpellEffect, Params = { DestVar = "Reach", SpellName = "ZyraThornPlantMissile", DataField = "CastRange" } },
    { Function = BBForNClosestVisibleUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Slot", SrcVar = "FirstSlot", SrcVarTable = "InstanceVars" } },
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
