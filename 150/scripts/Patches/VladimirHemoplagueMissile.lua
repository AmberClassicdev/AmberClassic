-- NOT RETAIL. VladimirHemoplagueMissile (1.0.0.132 script, which still runs on 1.0.0.150): Riot sent the burst with target 0 (35 of 35 in the replays);
-- the 132 script names Vladimir. Blood Lord Vladimir's own burst the same (22 of 22).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "VladHemoplague_nova.troy" }, Count = 2, Set = { TargetObjectVar = "Nothing" } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "VladHemoplague_BloodKing_nova.troy" }, Count = 2, Set = { TargetObjectVar = "Nothing" } },
}
