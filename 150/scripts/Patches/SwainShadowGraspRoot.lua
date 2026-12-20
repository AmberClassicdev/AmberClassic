-- NOT RETAIL. SwainShadowGraspRoot (1.0.0.132 script) with Grand Admiral Swain's effects (skin 3, GrandAdmiralSwain, a skin of 1.0.0.133-150).
-- The 1.0.0.150 stub of this script preloads the _grand variant beside each 132 name, one for one; Riot's server sends a skin's variant
-- itself (Shadow Shyvana and Underworld Twisted Fate in the 1.0.0.150/151 replays). No replay shows this skin: the pairing by name is a
-- choice. The skin is Swain's, the buff's caster (Attacker).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "SwainShadowGraspRootTemp.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "swainshadowgrasproot_grand.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "swain_shadowGrasp_magic.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "SkinID150" } },
      { Function = BBIf, Params = { Src1Var = "SkinID150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "swain_shadowgrasp_magic_grand.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
