-- NOT RETAIL. IreliaHitenStyle (1.0.0.132 script). Riot's 1.0.0.150/151 server sent irelia_hitenStlye_passive_glow_end.troy with the
-- glow each time the buff came on (replays 150 and 151: 81 of 114 glows, same packet, same bone BUFFBONE_GLB_WEAPON_1, flags 0x20), mostly
-- when Hiten Style's charge ran out; the 1.0.0.150 stub of this script preloads it and the 132 script never draws it. Drawn with every glow
-- (the 33 glows without it have no pattern found) and removed with the buff, as Riot's
-- server did (79 of 81, in the frame the glow itself leaves; median life 37 s).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "irelia_hitenStlye_passive_glow.troy" }, Count = 1, Blocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "irelia_hitenStlye_passive_glow_end.troy", Flags = 0,
          EffectIDVar = "GlowEnd150", EffectIDVarTable = "InstanceVars", BoneName = "BUFFBONE_GLB_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "IreliaTeamID",
          FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false } },
      { Function = "Matched" },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectRemove", Where = { EffectIDVar = "IreliaHitenStyle1" }, Before = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "GlowEnd150", EffectIDVarTable = "InstanceVars" } },
    } },
}
