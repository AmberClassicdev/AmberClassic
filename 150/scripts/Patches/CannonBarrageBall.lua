-- NOT RETAIL. CannonBarrageBall (1.0.0.132 script) with Special Forces Gangplank (skin 5, a skin of 1.0.0.133-150): each ball lands with
-- GangPlank_SpecialForces_R_point and bursts with GangPlank_SpecialForces_R_tar in place of pirate_cannonBarrage_point/_tar (replays 1.0.0.151
-- 14aa… and 6d…, 348 balls of skin 5; skins 0 and 2: 346 balls with the pirate_ ones). The ball's buff sits on a TestCube that the barrage's
-- cube put down, so it finds Gangplank the way the shipped AnnieTibbersBasicAttack finds Annie (BBGetChampionBySkinName on its team).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "pirate_cannonBarrage_point.troy" }, Count = 2, Blocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "BallTeam150" } },
      { Function = BBGetChampionBySkinName, Params = { Skin = "Gangplank", Team = TEAM_UNKNOWN, TeamVar = "BallTeam150", DestVar = "Gangplank150" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Gangplank150", SkinIDVar = "GangplankSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GangplankSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "GangPlank_SpecialForces_R_point.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "pirate_cannonBarrage_tar.troy" }, Count = 2, Blocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "BallTeam150" } },
      { Function = BBGetChampionBySkinName, Params = { Skin = "Gangplank", Team = TEAM_UNKNOWN, TeamVar = "BallTeam150", DestVar = "Gangplank150" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Gangplank150", SkinIDVar = "GangplankSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GangplankSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "GangPlank_SpecialForces_R_tar.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
