-- NOT RETAIL. MissileBarrageMissile2, the big missile of Corki's R (1.0.0.132 script binds the burst to the unit hit, on its spine): in
-- 1.0.0.150 Riot's server sent corki_MissleBarrage_DD_tar.troy unbound at the hit point, with no target unit and no bone (75 of 75 in the
-- 150/151 replays), as it did for the small missile's burst (MissileBarrageMissile.lua).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "corki_MissleBarrage_DD_tar.troy" },
    Set = { BindObjectVar = "Nothing", TargetObjectVar = "Nothing" }, Remove = { "BoneName" }, Count = 3 },
}
