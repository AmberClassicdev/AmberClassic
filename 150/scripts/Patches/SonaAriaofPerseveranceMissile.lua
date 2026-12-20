-- NOT RETAIL. SonaAriaofPerseveranceMissile (1.0.0.132 script: the heal of Aria of Perseverance on the most wounded ally). The 132 script draws
-- Global_Heal.troy on the ally; the 150 stub preloads sona_ariaheal_tar.troy instead, and Riot's 1.0.0.151 traffic (66598c1b) sends Sona_AriaHeal_tar
-- on the healed ally (bound to it, target it) and never Global_Heal.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Global_Heal.troy" }, Set = { EffectName = "Sona_AriaHeal_tar.troy" } },
}
