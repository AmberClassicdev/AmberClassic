-- NOT RETAIL. YorickUnholySymbiosis (1.0.0.132 script: Unholy Covenant) with the 1.0.0.143 change "Unholy Covenant no longer reduces true
-- damage" (patch notes V1.0.0.143, League of Legends wiki, revision of 6 August 2012): the reduction of BuffOnPreDamage now skips TRUE_DAMAGE.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBMath", Where = { Src1Var = "DamageAmount", DestVar = "DamageAmount" }, Blocks = {
    { Function = BBIf, Params = { Src1Var = "DamageType", Value2 = TRUE_DAMAGE, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}
