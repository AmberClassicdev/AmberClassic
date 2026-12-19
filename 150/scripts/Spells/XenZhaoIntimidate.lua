-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this buff with its name, icon and effect only). Challenged: the unit's armor
-- is reduced by 15% while it lasts (150 tooltips game_character_passiveDescription_XinZhao "reducing its armor by 15% for 3 seconds" and
-- game_buff_tooltip_XinZhaoIntimidate "This unit's armor has been reduced"). Added by XenZhaoPuncture (attacks) and XenZhaoSweep (Audacious Charge).
BuffTextureName = "XinZhao_TirelessWarrior.dds"
BuffName = "XinZhaoIntimidate"
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "xen_ziou_intimidate.troy", Flags = 0, EffectIDVar = "Mark",
    EffectIDVarTable = "InstanceVars", BoneName = "C_BUFFBONE_GLB_HEAD_LOC", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner",
    SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
    SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentArmorMod, TargetVar = "Owner", Delta = -0.15 } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "xen_ziou_intimidate.troy" } },
}
