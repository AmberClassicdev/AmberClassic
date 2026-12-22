-- NOT RETAIL. SwainBeamMinion (1.0.0.132 script) with Grand Admiral Swain's effects (skin 3, GrandAdmiralSwain, a skin of 1.0.0.133-150). The buff is the raven's and its caster the
-- target, so SwainDecrepify.lua hands it Swain's skin (SwainSkin).
-- The 1.0.0.150 stub of this script preloads them beside the 132 names. No replay shows this skin, but Riot's server sends a skin's own
-- effects itself (Shadow Shyvana, Underworld Twisted Fate and Wildfire Zyra in the 1.0.0.150 to 152 replays): the pairing by name is a choice.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "swain_disintegrationBeam_beam.troy" }, Count = 1, Blocks = {
      { Function = BBIf, Params = { Src1Var = "SwainSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "swain_disintegrationBeam_beam_Grand.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "swain_disintegrationBeam_tar.troy" }, Count = 1, Blocks = {
      { Function = BBIf, Params = { Src1Var = "SwainSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "swain_disintegrationBeam_tar_Grand.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "swain_disintegrationBeam_beam_idle.troy" }, Count = 1, Blocks = {
      { Function = BBIf, Params = { Src1Var = "SwainSkin", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "swain_disintegrationBeam_beam_idle_Grand.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
