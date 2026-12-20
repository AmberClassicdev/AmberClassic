-- Nautilus, Titan's Wrath: the burn's second half, (Effect4 + Coefficient * AP of NautilusPiercingGaze) / 2 one second after the hit
-- that dealt the first half (NautilusPiercingGazeShield.lua, with the Riot traffic it follows). NOT RETAIL: written for Amberline.
-- A burning champion shows nautilus_w_dmg_indicator_base.troy (preloaded by the 150 stub; champions only, RiotZed's 4.17 notes).
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "NautilusSkin" } },
    { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_W_dmg_indicator_submarine.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_W_dmg_indicator_terranian.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_W_dmg_indicator_Astro.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_w_dmg_indicator_base.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Indicator", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Total", SpellName = "NautilusPiercingGaze", Effect = 4, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Value = 0.5, DestVar = "Tick", DestVarTable = "InstanceVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusPiercingGaze", DataField = "Coefficient" } },
  { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.5, DestVar = "TickRatio", DestVarTable = "InstanceVars",
      MathOp = MO_MULTIPLY } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastTick", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = false }, SubBlocks = {
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
        DamageVar = "Tick", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLPERSIST,
        PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "TickRatio", SpellDamageRatioVarTable = "InstanceVars",
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}
