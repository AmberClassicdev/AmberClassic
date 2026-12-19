-- NOT RETAIL. JaxRelentlessAssaultSpeed (1.0.0.132 script: Grandmaster's Might's active, 25/45/65 + 20% attack damage and ability power) with the
-- 1.0.0.136 change "removed the bonus AD and AP on activation, added bonus armor and magic resistance" (Jax's patch history on the League of
-- Legends wiki). The wiki of October 2012: "Armor bonus 25 / 35 / 45 (+ 30% bonus AD)", "Magic resist bonus 25 / 35 / 45 (+ 20% AP)". The
-- 25/35/45 is a BbScriptOverrides row (BonusADAP); this patch turns the two stats into armor and magic resist and the bonus AD factor into 0.3.
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncFlatPhysicalDamageMod" }, Set = { Stat = IncFlatArmorMod } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncFlatMagicDamageMod" }, Set = { Stat = IncFlatSpellBlockMod } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBMath", Where = { DestVar = "BonusAD", Src2Var = "Multiplier" }, Remove = { "Src2Var" }, Set = { Src2Value = 0.3 } },
}
