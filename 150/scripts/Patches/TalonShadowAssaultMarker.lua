-- NOT RETAIL. TalonShadowAssaultMarker (1.0.0.132 script: a blade of Shadow Assault on the ground). Riot's server names no target for the blade's
-- circle (talon_ult_blade_hold and its dragon variant, 384 of 384 in the 1.0.0.148 to 152 replays); the 132 script names Talon.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { TargetObjectVar = "Attacker" }, Count = 2, Set = { TargetObjectVar = "Nothing" } },
}
