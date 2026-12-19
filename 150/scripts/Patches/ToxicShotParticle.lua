-- NOT RETAIL. ToxicShotParticle (1.0.0.132 script: the poison of Teemo's Toxic Shot) with the 1.0.0.145 changes (Teemo's patch history on the League
-- of Legends wiki): "Initial damage increased to 10 / 20 / 30 / 40 / 50 (+ 40% AP) from 9 / 18 / 27 / 36 / 45 (+ 14% AP)" and "Poison ability power
-- ratio reduced to (+ 10% AP) from (+ 14% AP)". The impact is the first hit of the buff (1.5 x the tick: 9 / 18 / 27 / 36 / 45); the row of
-- BbScriptOverrides.Line150.StoZ.cs makes it 5/3 x the tick (10 / 20 / 30 / 40 / 50, the 150 tooltip's Effect3) and this patch sets the two ratios.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "DamagePerTickFirst", SpellDamageRatio = 0.14 },
    Set = { SpellDamageRatio = 0.4 } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "DamagePerTick", SpellDamageRatio = 0.14 },
    Set = { SpellDamageRatio = 0.1 } },
}
