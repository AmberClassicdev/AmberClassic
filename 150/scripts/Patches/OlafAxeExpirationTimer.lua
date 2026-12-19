-- NOT RETAIL. OlafAxeExpirationTimer (1.0.0.132 script: the axe on the ground; Olaf picking it up takes 6 s off Undertow's cooldown) with the
-- 1.0.0.135 change "Cooldown reduction from picking up the axe reduced to 4.5 seconds from 6" (Olaf's patch history on the League of Legends
-- wiki). The 150 tooltip says the same: "If Olaf picks up the axe, the ability's cooldown is reduced by 4.5 seconds."
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBMath", Where = { Src1Var = "Cooldown", DestVar = "Cooldown", MathOp = "MO_SUBTRACT", Src2Value = 6 }, Set = { Src2Value = 4.5 } },
}
