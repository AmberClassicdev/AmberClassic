-- NOT RETAIL. SpellFlux (1.0.0.132 script: Ryze's Spell Flux) with the 1.0.0.139 change "New Effect: Has a 1% Mana ratio." (Ryze's patch
-- history on the League of Legends wiki; the 1.0.0.150 tooltip: "Each bounce deals @Effect1Amount@ (+AP) plus @Effect3Amount@% of Ryze's
-- maximum Mana", Effect3 1 in the 1.0.0.150 spell data). Each bounce adds 1% of Ryze's maximum mana to its damage before the Desperate Power
-- splash takes half of it, as Overload and Rune Prison do with theirs.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBMath", Where = { DestVar = "UltDamage" },
    Before = {
      { Function = BBGetPAROrHealth, Params = { DestVar = "PAR", OwnerVar = "Owner", Function = GetMaxPAR, PARType = PAR_MANA } },
      { Function = BBMath, Params = { Src1Var = "PAR", Src1Value = 0, Src2Value = 0.01, DestVar = "ManaDamage", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "ManaDamage", Src2Var = "Damage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
    } },
}
