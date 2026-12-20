-- NOT RETAIL. GalioRighteousGustMissile (1.0.0.132 script).
-- Gatekeeper Galio (skin 4, a skin of 1.0.0.133-150): the 1.0.0.150 stubs preload the galio_gatekeeper_* variants and Riot's server picks
-- them itself (1.0.0.151 replay with an Order Galio of skin 4: 240 galio_gatekeeper_windTunnel_rune, no galio_windTunnel_rune; the replay is seen from Galio's team, so the other team's
-- galio_gatekeeper_windtunnel_rune_red is the stub's preload, a choice; skins 0 and 1 keep the plain ones).
-- The rune cube finds Galio on its team the way the shipped AnnieTibbersBasicAttack finds Annie (BBGetChampionBySkinName).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "galio_windTunnel_rune.troy" }, Count = 1, Blocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "GalioTeam150" } },
      { Function = BBGetChampionBySkinName, Params = { Skin = "Galio", Team = TEAM_UNKNOWN, TeamVar = "GalioTeam150", DestVar = "Galio150" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Galio150", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "galio_gatekeeper_windTunnel_rune.troy", EffectNameForOtherTeam = "galio_gatekeeper_windtunnel_rune_red.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
