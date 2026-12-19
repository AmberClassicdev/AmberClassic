-- NOT RETAIL. ViktorChaosStormAOE (1.0.0.132 script: the storm's own buff) with the 1.0.0.136 fix "Chaos Storm: Fixed a bug where it disappeared
-- when Viktor died (though it will not respond to commands while Viktor is dead)" (Viktor's patch history on the League of Legends wiki,
-- V1.0.0.136). The 132 buff removes itself, and so kills the storm, on the first update after its caster dies (BBIf Caster CO_IS_DEAD); that
-- test goes, and the storm lives out its 7 seconds. A dead Viktor cannot cast, so the redirect (ViktorChaosStormGuide) is not given.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Caster", CompareOp = "CO_IS_DEAD" }, Blocks = {} },
  -- The 1.0.0.150 release's own stub of this script sets PersistsThroughDeath = true; the 1.0.0.132 script has no such global.
  { Global = "PersistsThroughDeath", Value = true, New = true },
  -- The 1.0.0.150 release's own stub of this script sets NonDispellable = true; the 1.0.0.132 script has no such global.
  { Global = "NonDispellable", Value = true, New = true },
}
