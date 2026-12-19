-- NOT RETAIL. SummonerHeal (1.0.0.132 script: 140 + 25 per level, Recently Healed for 25 seconds) at its 1.0.0.150 figures. Patch notes
-- V1.0.0.136, Summoner Spells, Heal: "Base heal amount reduced to 120 from 140. Recently Healed debuff duration increased to 35 seconds
-- from 25."; V1.0.0.139: "Heal: base value reduced to 100 from 145." (the level 1 figure: 120 + 25). The 1.0.0.150 client text
-- (game_spell_description_SummonerHeal): "Restores 100-525 Health", which is 75 + 25 per level from level 1 to 18 with the script's
-- unchanged 25 per level. The 35 seconds rest on the 1.0.0.136 note alone (no 1.0.0.150 text gives the duration).
Patches = {
  { Global = "SpellUpdateTooltipBuildingBlocks", Function = "BBMath", Where = { Src1Var = "BonusHeal", Src2Value = 140, MathOp = "MO_ADD" }, Set = { Src2Value = 75 } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBMath", Where = { Src1Var = "BonusHeal", Src2Value = 140, MathOp = "MO_ADD" }, Set = { Src2Value = 75 } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SummonerHealCheck", Duration = 25 }, Set = { Duration = 35 } },
}
