-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Pale Cascade orb (a circle missile round Diana, 150 from her). Every 75 units flown (the record's update interval) it counts one; from
-- the third count on it looks for an enemy within 165: it bursts on it (the enemies within 165 of the orb take the orb's damage,
-- CharVars.OrbDamage) and ends. The burst shows diana_w_orb_end.troy where the orb was and diana_w_tar.troy on each enemy (the _valkyrie
-- names for skin 1); the third burst puts the shield back (diana_w_shield_refreshed.troy, which Riot killed 0.05-4.2 s after it, with the shield: DianaShield removes it).
-- The count: in Riot's 1.0.0.150 and 1.0.0.151 replays (150/replays) no orb bursts sooner than 0.55 s after the cast, and on a unit Diana is
-- attacking the first burst comes at 0.55-0.58 s in 171 of 212 casts, often two or three orbs at once. Three updates of 75 units at the
-- record's 2.6 rad/s round a 150 circle take 0.58 s; the shipped Fox-Fire orb (AhriFoxFireMissile, same record numbers) counts
-- SpellVars.Ready to three the same way before it looks for a target.
-- The 165: not measured. DianaOrbs' CastRadiusSecondary (315) less the orbit's 150; with the earlier 100 an orb never reached a unit at
-- Diana's attack range (in the replays the unit she attacks is hit by an orb within one turn in 212 of 235 casts).
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Burst", SrcValue = false } },
  { Function = BBMath, Params = { Src1VarTable = "SpellVars", Src1Var = "Ready", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "SpellVars", DestVar = "Ready" } },
  { Function = BBIf, Params = { Src1VarTable = "SpellVars", Src1Var = "Ready", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "MissilePosition", Range = 165, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Burst", SrcValue = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Burst", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DianaSkin" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    -- Diana_W_orb_end stands on the ground in Riot's 1.0.0.151 replays (451 of 578 at 0, the rest within 2); MissilePosition is at the
    -- orb's height, where BBSpellEffectCreate raises an unbound effect, so the effect takes the ground under it.
    { Function = BBGetGroundHeight, Params = { QueryPosVar = "MissilePosition", GroundPosVar = "EffectGround" } },
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_orb_end_valkyrie.troy", BindObjectVar = "Nothing", PosVar = "EffectGround", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_orb_end.troy", BindObjectVar = "Nothing", PosVar = "EffectGround", TargetObjectVar = "Nothing", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "MissilePosition", Range = 165, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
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
      { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Refreshed", SrcValue = 1 } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaShield", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "OrbShieldDuration", DurationVarTable = "CharVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_w_shield_refreshed.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing", EffectIDVar = "RefreshFx", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaOrbs", ResetDuration = 0 } },
    } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
  } },
}
