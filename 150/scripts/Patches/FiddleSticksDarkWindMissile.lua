-- NOT RETAIL. FiddleSticksDarkWindMissile, Dark Wind (E) (1.0.0.132 script) with the 1.0.0.140 change "Now deals 50% increased damage to minions" (patch notes 1.0.0.140,
-- riftpatchnotes.com). The script's one damage call is kept for champions; any other unit takes it with the base part and the ability power
-- part both times 1.5 (PercentOfAttack scales the base part only, so the ratio 0.45 is written 0.675). Monsters count as minions here: the
-- notes do not separate them.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "BaseDamage" },
    Blocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = { { Function = "Matched" } } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched", Set = { PercentOfAttack = 1.5, SpellDamageRatio = 0.675 } } } },
    } },
}
