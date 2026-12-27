-- NOT RETAIL. MissFortuneBulletsClone (1.0.0.132 script): Bullet Time's waves deal physical damage in 1.0.0.150.
-- Patch notes V1.0.0.139: "Bullet Time: now deals physical damage." Riot's 1.0.0.150/151 server sends the waves' damage with the
-- physical type (ApplyDamage type byte 0x04 after 36 casts read); the 132 script deals magic damage.
-- The script adds 0.45 of her bonus attack damage itself; the call's PhysicalDamageRatio 1, without effect on magic damage, would add the whole bonus
-- a second time once the damage is physical. Riot's 1.0.0.150/151 replays (297 wave hits on champions): 184 are exact with 0.45, none with 1.45.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Set = { DamageType = PHYSICAL_DAMAGE, PhysicalDamageRatio = 0 } },
}
