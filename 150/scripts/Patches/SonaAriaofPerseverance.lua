-- NOT RETAIL. SonaAriaofPerseverance (1.0.0.132 script) with the 1.0.0.143 change "Global cooldown reduced to 0.5 seconds from 2" (patch notes, Sona's patch
-- history on the League of Legends wiki). Casting a song puts her two other songs on a cooldown of 2 x (1 + cooldown reduction) when theirs is
-- shorter; the 2 becomes 0.5. Cooldown reduction still scales it, as in the 132 script (the notes do not say otherwise).
-- The heal on Sona: the 132 script draws Global_Heal.troy, which the 150 stub no longer preloads; it preloads sona_ariaheal_tar.troy, and
-- Riot's 1.0.0.151 traffic sends Sona_AriaHeal_tar on Sona at each cast (314 of 314 casts, bound to her, target her) and never Global_Heal.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Global_Heal.troy" }, Set = { EffectName = "Sona_AriaHeal_tar.troy" } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBMath", Where = { DestVar = "CooldownPerc", MathOp = "MO_MULTIPLY", Src1Value = 2 }, Set = { Src1Value = 0.5 } },
}
