-- NOT RETAIL. SprayAndPrayAttack, Spray and Pray's bolt (1.0.0.132 script) with the 1.0.0.143 falloff: "Each bolt deals 20% less damage to
-- subsequent targets down to a minimum of 40% damage" (patch notes 1.0.0.143; FullAutomatic Effect3 and Effect4 of the player's 150 spell data,
-- read here at Twitch's rank). The bolt's hit count is CharVars SprayHits, cleared by FullAutomatic at each launch; the damage call is the
-- shipped one with its PercentOfAttack read from the factor (1, 0.8, 0.6, 0.4, 0.4 ...).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "BaseDamage" },
    Blocks = {
      { Function = BBGetSpellEffect, Params = { DestVar = "Falloff", Effect = 3, SpellName = "FullAutomatic", LevelVar = "Level" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Floor", Effect = 4, SpellName = "FullAutomatic", LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "SprayHits", Src1VarTable = "CharVars", Src2Var = "Falloff", Src1Value = 0, Src2Value = 0,
        DestVar = "Lost", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src2Var = "Lost", Src1Value = 100, Src2Value = 0, DestVar = "Percent", MathOp = MO_SUBTRACT } },
      { Function = BBMath, Params = { Src1Var = "Percent", Src2Var = "Floor", Src1Value = 0, Src2Value = 0, DestVar = "Percent", MathOp = MO_MAX } },
      { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 100, DestVar = "Factor", MathOp = MO_DIVIDE } },
      { Function = "Matched", Set = { PercentOfAttack = 0, PercentOfAttackVar = "Factor" } },
      { Function = BBMath, Params = { Src1Var = "SprayHits", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "SprayHits",
        DestVarTable = "CharVars", MathOp = MO_ADD } },
    } },
}
