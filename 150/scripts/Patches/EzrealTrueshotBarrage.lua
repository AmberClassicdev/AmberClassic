-- NOT RETAIL. EzrealTrueshotBarrage (1.0.0.132 script). Pulsefire Ezreal (skin 5): the hit draws Ezreal__Pulsefire_TrueShot_tar.troy
-- (two underscores; particle in the 150 client, preloaded by the 150 stub) in place of Ezreal_TrueShot_tar.troy, same bone: 141 in the five
-- LoLReplay replays of 1.0.0.151 with the skin, the plain one never (same protocol, no Ezreal change in the 151 notes).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Ezreal_TrueShot_tar.troy" }, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "PulsefireSkin" } },
    { Function = BBIf, Params = { Src1Var = "PulsefireSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "Ezreal__Pulsefire_TrueShot_tar.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}
