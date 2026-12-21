-- NOT RETAIL. ViktorDeathRay (1.0.0.132 script: Viktor's E): the beam's unit is a TestCubeRender, as in the 1.0.0.150 release's stub of this
-- script (it preloads that character) and on Riot's own server (a 1.0.0.145 game, 28 August 2012, 44 casts), not a MaokaiSproutling. In the same
-- game the unit goes 700 in 0.909 s, and keeps that time on a path a wall cuts short: what BBMove's 700, 500 and 550 give here already.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpawnMinion", Set = { Skin = "TestCubeRender", Name = "TestCubeRender" } },
}
