-- NOT RETAIL. RivenFengShuiEngine, Blade of the Exile (R): the 1.0.0.132 script creates exile_ult_attack_buf.troy on l_hand and a second one on
-- r_hand (with "RivenBladePiece" as the other team's name). Riot's 1.0.0.151 servers sent the l_hand one alone (29 casts of 29, no r_hand, no
-- RivenBladePiece; Riven has no change in the 1.0.0.151 notes).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_ult_attack_buf.troy", BoneName = "r_hand" },
    Blocks = {} },
}
