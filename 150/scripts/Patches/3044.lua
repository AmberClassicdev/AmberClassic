-- NOT RETAIL. Phage (1.0.0.132 script: 25% chance, 30% slow for 2.5 seconds, the same for a ranged holder) at its 1.0.0.150 figures. Patch
-- notes V1.0.0.150, Items, Phage: "Slow duration reduced to 2 seconds from 2.5. Slow for ranged attacks reduced to 20% from 30%." The
-- 1.0.0.150 client text says the same (game_item_tooltip_3044: "a 25% chance to reduce your target's Movement Speed by 30% for 2 seconds (20%
-- slow for ranged attacks)") and the release's stub of this script preloads internal_20slow beside internal_30slow. The ranged test is the
-- one Frozen Mallet's 1.0.0.132 script makes (CO_IS_RANGED on the holder).
Patches = {
  { Global = "ItemOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Internal_30Slow" }, Blocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_RANGED }, SubBlocks = {
        { Function = "Matched", Set = { BuffName = "Internal_20Slow", Duration = 2 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = "Matched", Set = { Duration = 2 } },
      } },
    } },
  { Global = "ItemOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "ItemSlow" }, Set = { Duration = 2 } },
}
