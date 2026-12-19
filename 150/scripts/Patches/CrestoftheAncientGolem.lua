-- NOT RETAIL. CrestoftheAncientGolem (1.0.0.132 script: the Ancient Golem's blue buff) with the 1.0.0.136 change (patch notes V1.0.0.136, General:
-- "Crest of the Ancient Golem scaling Mana Regeneration reduced to 0.5% of maximum Mana/Energy from 1%"). The 132 buff gives 1% of the holder's
-- maximum mana and 1% of its maximum energy as flat regeneration each stat update (two BBMath MO_MULTIPLY 0.01); both become 0.005. The
-- 2012 wiki page of the buff (before 13 November 2012) reads the same: "0.5% of their maximum mana (or energy) per second".
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBMath", Where = { Src1Var = "MaxMana", DestVar = "ManaRegen", Src2Value = 0.01 },
    Set = { Src2Value = 0.005 } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBMath", Where = { Src1Var = "MaxEnergy", DestVar = "EnergyRegen", Src2Value = 0.01 },
    Set = { Src2Value = 0.005 } },
}
