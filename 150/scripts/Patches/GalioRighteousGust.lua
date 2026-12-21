-- NOT RETAIL. GalioRighteousGust (1.0.0.132 script). Gatekeeper Galio (skin 4) throws another missile, GalioRGMGatekeeper, which the 1.0.0.150
-- stub preloads beside GalioRighteousGustMissile: Riot's 1.0.0.151 server sent 40 of the first and none of the second for a Galio of skin 4,
-- and only the second for skins 0 and 1 (45 and 44).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSetSpell", Where = { SpellName = "GalioRighteousGustMissile" }, Blocks = {
      { Function = "Matched" },
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "GalioSkin150" } },
      { Function = BBIf, Params = { Src1Var = "GalioSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { SpellName = "GalioRGMGatekeeper" } },
      } },
    } },
}
