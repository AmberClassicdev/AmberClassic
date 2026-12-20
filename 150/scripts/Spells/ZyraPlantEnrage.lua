-- Zyra, Stranglethorns: a plant inside the thicket shoots half as fast again (see ZyraBrambleZone.lua and ZyraThorn.lua). NOT RETAIL:
-- written for Amberline; the plants' buffs read this buff.
-- zyra_plant_enrage: the effect the 1.0.0.150 stub preloads, on the plant while the buff lasts, on its bone Vine_5 (both plant skeletons
-- have it). Before, it was bound with no bone, at the plant's feet (owner, 20 December 2026: "les plantes dans le R ne sont pas enragées").
-- The bone: the 1.0.0.150 record ZyraVengefulPlant puts its plant enrage effect on Vine_5 (AutoBuffActivateAttachBoneName), and the
-- RiotZed 4.17 kit binds Zyra_Plant_Enrage there too.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "Vine_5", EffectName = "Zyra_Plant_Enrage.troy", Flags = 0, EffectIDVar = "EnrageFx", EffectIDVarTable = "InstanceVars",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "EnrageFx", EffectIDVarTable = "InstanceVars" } },
}
