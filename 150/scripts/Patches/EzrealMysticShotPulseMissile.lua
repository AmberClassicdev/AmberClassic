-- NOT RETAIL. EzrealMysticShotPulseMissile (1.0.0.132 script), the Mystic Shot that Pulsefire Ezreal (skin 5) alone fires. Its hit draws
-- Ezreal_PulseFire_mysticshot_tar.troy (particle in the 150 client, preloaded by the 150 stub) where the 132 script draws
-- Ezreal_mysticshot_tar.troy: 382 hits in the five LoLReplay replays of 1.0.0.151 with the skin, the plain one never (same protocol, no
-- Ezreal change in the 151 notes).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Ezreal_mysticshot_tar.troy" }, Count = 3,
    Set = { EffectName = "Ezreal_PulseFire_mysticshot_tar.troy" } },
}
