-- NOT RETAIL. DeathfireGraspSpell, the active of Deathfire Grasp (1.0.0.132 script: 30% of the target's current health + 3.5% per 100 ability
-- power, 200 at least) at its 1.0.0.150 figures. Patch notes V1.0.0.150, Items, Deathfire Grasp: "Active base damage reduced to 15% current
-- health from 25%. Ability power ratio increased to 5% per 100 Ability Power from 4%." The 1.0.0.150 client text says the same
-- (game_item_tooltip_3128: "(15% +5% per 100 Ability Power) with a minimum of 200 damage (60 second cooldown)").
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBMath", Where = { DestVar = "apMod", MathOp = "MO_MULTIPLY" }, Set = { Src1Value = 0.0005 } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBMath", Where = { DestVar = "percentBurn", MathOp = "MO_ADD" }, Set = { Src1Value = 0.15 } },
}
