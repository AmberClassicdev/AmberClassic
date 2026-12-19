-- NOT RETAIL. AtmasImpaler, the buff of Atma's Impaler (1.0.0.132 script: attack damage equal to 2% of maximum health) at its 1.0.0.150
-- figure. Patch notes V1.0.0.138, Items: "Atma's Impaler: health to damage conversion lowered to 1.5% from 2%." The 1.0.0.150 client text
-- says the same (game_item_tooltip_3005: "(1.5% of your maximum Health)").
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBMath", Where = { Src1Var = "OwnerHealth", MathOp = "MO_MULTIPLY" }, Set = { Src2Value = 0.015 } },
}
