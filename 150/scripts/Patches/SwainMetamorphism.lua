-- NOT RETAIL. SwainMetamorphism (1.0.0.132 script) with Grand Admiral Swain's effects (skin 3, GrandAdmiralSwain, a skin of 1.0.0.133-150). They come on top of the 132 effects:
-- the stub lists the three 132 names first, then three names of the skin (and its return to human form last), and the 132 particle files name
-- GrandAdmiralSwain themselves, so the client treats them for this skin.
-- The 1.0.0.150 stub of this script preloads them beside the 132 names. No replay shows this skin, but Riot's server sends a skin's own
-- effects itself (Shadow Shyvana, Underworld Twisted Fate and Wildfire Zyra in the 1.0.0.150 to 152 replays): the pairing by name is a choice.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "swain_grand_metamorphism_demonform_small.troy", Flags = 0, EffectIDVar = "GrandFx1",
              EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
              UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
              FacesTarget = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "swain_grand_metamorphism_demonform.troy", Flags = 0, EffectIDVar = "GrandFx2",
              EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
              UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
              FacesTarget = false } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Swain_Grand_Skin_Flash.troy", Flags = 0, EffectIDVar = "GrandFx3",
              EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
              UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
              FacesTarget = false } },
      } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectRemove, Params = { EffectIDVar = "GrandFx1", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectRemove, Params = { EffectIDVar = "GrandFx2", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectRemove, Params = { EffectIDVar = "GrandFx3", EffectIDVarTable = "InstanceVars" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "swain_grand_metamorh_human.troy", Flags = 0, EffectIDVar = "GrandFx4",
              EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
              UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
              FacesTarget = false } },
      } },
    } },
}
