-- NOT RETAIL. RapidReload, Hextech Shrapnel Shells (Corki's passive) (1.0.0.132 script) with the 1.0.0.146 change "no longer benefits from
-- critical strikes" (patch notes 1.0.0.146, riftpatchnotes.com; the 150 tooltip: "true damage equal to 10% of his total Attack Damage"). The
-- 132 script takes 10% of the hit's damage (DamageAmount, doubled by a critical strike); the patch takes 10% of his total attack damage.
Patches = {
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBMath", Where = { DestVar = "TrueDamageAmount", Src2Var = "DamageAmount" },
    Blocks = {
      { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Attacker", DestVar = "AttackTotal" } },
      { Function = "Matched", Set = { Src2Var = "AttackTotal" } },
    } },
}
