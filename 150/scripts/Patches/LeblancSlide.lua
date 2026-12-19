-- NOT RETAIL. LeblancSlide, LeBlanc's Distortion return window (1.0.0.132 script), with the 1.0.0.142 change (LeBlanc's patch history on the
-- League of Legends wiki): "Casting Mimic no longer disables LeBlanc's ability to return to Distortion's origin point and vice versa." In 132
-- a cast of Mimic's Distortion (leblancslidem) ended this window (doNotTeleport, the buff removed). That branch is taken out; the window's own
-- return branch (and its 0.25 s hold on the other slot when both windows are up) stays as shipped. LeblancSlideM has the mirror patch.
Patches = {
  { Global = "BuffOnSpellCastBuildingBlocks", Function = "BBIf", Where = { Src1Var = "SpellName", Value2 = "leblancslidem" }, Blocks = {} },
}
