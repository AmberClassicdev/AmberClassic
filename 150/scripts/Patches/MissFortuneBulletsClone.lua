-- NOT RETAIL. MissFortuneBulletsClone (1.0.0.132 script): Bullet Time's waves deal physical damage in 1.0.0.150.
-- Patch notes V1.0.0.139: "Bullet Time: now deals physical damage." Riot's 1.0.0.150/151 server sends the waves' damage with the
-- physical type (ApplyDamage type byte 0x04 after 36 casts read); the 132 script deals magic damage.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Set = { DamageType = PHYSICAL_DAMAGE } },
}
