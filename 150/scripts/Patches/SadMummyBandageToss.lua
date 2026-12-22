-- NOT RETAIL. SadMummyBandageToss, Bandage Toss's missile (1.0.0.132 script). Sad Robot Amumu (skin 7, added after 132): the 1.0.0.150 stub
-- preloads amumu_sadrobot_bandagetoss_tar.troy beside bandagetoss_tar.troy. Riot's 1.0.0.151 server drew BandageToss_tar.troy as the 132
-- script does (replays, 116 effects, same shape as ours); no replay has Sad Robot, so the variant in place of the base impact follows what
-- Riot's server did for the other skins added after 132 (Zombie Brand, Foxfire Ahri) and is a choice.
-- Damage: 70% of the ability power on 1.0.0.150 (its tooltip and spell data, and the wiki of November 2012), not the 132 script's 100%.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { SpellDamageRatio = 1 }, Count = 3, Set = { SpellDamageRatio = 0.7 } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "BandageToss_tar.troy" }, Count = 3, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "AmumuSkin150" } },
    { Function = BBIf, Params = { Src1Var = "AmumuSkin150", Value2 = 7, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "amumu_sadrobot_bandagetoss_tar.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}
