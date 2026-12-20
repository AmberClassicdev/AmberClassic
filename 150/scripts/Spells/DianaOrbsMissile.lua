-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Pale Cascade orb (a circle missile round Diana). Every 75 units flown it looks for an enemy within 100: it bursts on it
-- (the enemies within 150 of the orb take the orb's damage, CharVars.OrbDamage) and ends. The burst shows diana_w_orb_end.troy where
-- the orb was and diana_w_tar.troy on each enemy (the _valkyrie names for skin 1); the third burst puts the shield back
-- (diana_w_shield_refreshed.troy).
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Burst", SrcValue = false } },
  { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "MissilePosition", Range = 100, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Burst", SrcValue = true } },
  } },
  { Function = BBIf, Params = { Src1Var = "Burst", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DianaSkin" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_orb_end_valkyrie.troy", BindObjectVar = "Nothing", PosVar = "MissilePosition", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_orb_end.troy", BindObjectVar = "Nothing", PosVar = "MissilePosition", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "MissilePosition", Range = 150, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "OrbDamage", DamageVarTable = "CharVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_tar_valkyrie.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
    } },
    { Function = BBMath, Params = { Src1Var = "OrbsBurst", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "OrbsBurst" } },
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "OrbsBurst", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "ShieldAmount", SrcVar = "OrbShield", SrcVarTable = "CharVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaShield", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "OrbShieldDuration", DurationVarTable = "CharVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_shield_refreshed.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaOrbs", ResetDuration = 0 } },
    } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
  } },
}
