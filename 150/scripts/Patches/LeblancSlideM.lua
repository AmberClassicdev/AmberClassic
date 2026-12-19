-- NOT RETAIL. LeblancSlideM, the return window of Mimic's Distortion (1.0.0.132 script), with the 1.0.0.142 change (LeBlanc's patch history on
-- the League of Legends wiki): "Casting Mimic no longer disables LeBlanc's ability to return to Distortion's origin point and vice versa." In 132
-- a cast of Distortion (LeblancSlide) ended this window (doNotTeleport, the buff removed). That branch is taken out; the window's own return
-- branch stays as shipped. LeblancSlide has the mirror patch.
Patches = {
  { Global = "BuffOnSpellCastBuildingBlocks", Function = "BBIf", Where = { Src1Var = "SpellName", Value2 = "LeblancSlide" }, Blocks = {} },
}
