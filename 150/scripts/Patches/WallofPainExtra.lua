-- NOT RETAIL. WallofPainExtra, the debuff of Karthus's Wall of Pain (1.0.0.132 script), with the 1.0.0.146 change (Karthus's patch history on the
-- League of Legends wiki): "No longer reduces armor." and "Magic resist reduction changed to 15% at all ranks from a flat 15 / 20 / 25 / 30 / 35."
-- The 150 data (Effect1 15 at every rank) and tooltip ("Magic Resist reduced by @Effect1Amount@%", no armor) agree. The 132 buff lowered both
-- stats by the flat ArmorMod; here the armor block goes and the magic resist one becomes a percentage (ArmorMod is -0.15, a BbScriptOverridesLine row).
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncFlatArmorMod" }, Blocks = {} },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncFlatSpellBlockMod" }, Set = { Stat = IncPercentSpellBlockMod } },
}
