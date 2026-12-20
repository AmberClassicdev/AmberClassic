-- NOT RETAIL. XerathLocusOfPower (1.0.0.132 script: Xerath's W). The 150 stub preloads xerath_darkiron_magmadrip.troy, which the 132 script never
-- draws. Riot's 1.0.0.151 traffic (462aa71d, a skin 0 Xerath: CreateHero skin id 0) sends Xerath_DarkIron_MagmaDrip.troy twice at each Locus of
-- Power, bound to Xerath on R_Foot and L_Foot (the group's bone hashes), with the buff and the three beams; the 151 notes say nothing of Xerath.
-- So the drips are drawn on every skin, as Riot's server did, and taken back with the other particles when the buff ends.
Patches = {
  -- Riot's effect ids give the order: left foot, right foot, then the 1.0.0.132 script's buf and three beams.
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Xerath_LocusOfPower_buf.troy" }, Before = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Xerath_DarkIron_MagmaDrip.troy", Flags = 0, EffectIDVar = "MagmaDripL", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "L_Foot", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Xerath_DarkIron_MagmaDrip.troy", Flags = 0, EffectIDVar = "MagmaDripR", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "R_Foot", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "MagmaDripR", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "MagmaDripL", EffectIDVarTable = "InstanceVars" } },
    } },
}
