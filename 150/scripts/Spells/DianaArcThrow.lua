-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Crescent Strike's bolt (a circle missile, see DianaArc). Every 51 units flown (LuaOnMissileUpdateDistanceInterval) it strikes the
-- enemies within 100 (the record's LineWidth) of it that it has not struck (DianaArcTarget marks them). Within 60 of the arc's end it
-- explodes: the enemies within 195 (DianaArc's CastRadius) are struck, and the bolt ends.
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "MissilePosition", Range = 100, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", BuffName = "DianaArcTarget", AttackerVar = "Owner" }, SubBlocks = {
      
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "CharVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DianaArcTarget", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 1.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DianaMoonlight", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, Duration = 0, DurationVar = "MoonlightDuration", DurationVarTable = "CharVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
  { Function = BBDistanceBetweenPoints, Params = { Point1Var = "MissilePosition", Point2VarTable = "CharVars", Point2Var = "DianaArcEnd", DestVar = "ToEnd" } },
  { Function = BBIf, Params = { Src1Var = "ToEnd", Value2 = 60, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_end.troy", BindObjectVar = "Nothing", PosVar = "MissilePosition", TargetObjectVar = "Owner", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 200, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "MissilePosition", Range = 195, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", BuffName = "DianaArcTarget", AttackerVar = "Owner" }, SubBlocks = {
        
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
        { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageVarTable = "CharVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "diana_q_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DianaArcTarget", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 1.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DianaMoonlight", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, Duration = 0, DurationVar = "MoonlightDuration", DurationVarTable = "CharVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
  } },
}
