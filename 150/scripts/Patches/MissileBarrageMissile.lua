-- NOT RETAIL. MissileBarrageMissile, Corki's R (1.0.0.132 script binds the burst to the unit hit, on its spine): in 1.0.0.150 Riot's server
-- sent corki_MissleBarrage_std_tar.troy unbound at the hit point, with no target unit (230 of 230 in the 150/151 replays).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "corki_MissleBarrage_std_tar.troy" },
    Set = { BindObjectVar = "Nothing", TargetObjectVar = "Nothing" }, Remove = { "BoneName" }, Count = 3 },
}
