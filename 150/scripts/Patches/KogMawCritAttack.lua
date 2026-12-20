-- NOT RETAIL. KogMawCritAttack (1.0.0.132 script: Kog'Maw's critical attack) on 1.0.0.150. The 132 script draws KogMawSpatter on an AI unit it hits
-- (KogMawChineseBasicAttack_tar on skin 5); the 150 critical record names KogMawSpatter_crit as its hit effect, switched off (HaveHitEffect 0),
-- and the 150 stub preloads kogmawspatter_crit.troy in place of kogmawspatter.troy: the critical splash is drawn by the script under its crit name.
-- 1.0.0.151 replays (same protocol, no Kog'Maw change in the 151 notes; 6204835c, 87004ffe) show Riot's server sending both KogMawSpatter
-- (normal swings: the 132 script's draw stays, though the 150 record also has the client draw it) and KogMawSpatter_crit.
-- This patch renames the effect the script draws; the skin 5 branch stays (the stub still preloads kogmawchinesebasicattack_tar.troy).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "KogMawSpatter.troy" },
    Set = { EffectName = "KogMawSpatter_crit.troy" } },
}
