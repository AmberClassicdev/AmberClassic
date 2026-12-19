-- NOT RETAIL. Feast_internal, the size and health of Cho'Gath's Feast stacks (1.0.0.132 script), with the 1.0.0.144 change (patch notes
-- 1.0.0.144, wiki Cho'Gath/Patch_history): "Now grants Cho'Gath up to 50 additional attack range based on both rank and amount of stacks".
-- The figures are the wiki's Cho'Gath page of 30 October 2012 (WikiTeam dump): bonus attack range per stack 3.8/6.1/8.3, total bonus range
-- 23/37/50 at six stacks. The per-stack value here is the total divided by six (23/6, 37/6, 50/6), which gives both lines of the page
-- after rounding; the client's own formula is not known.
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncFlatHPPoolMod" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBSetVarInTable, Params = { DestVar = "RangePerStack", SrcValueByLevel = { 3.8333333, 6.1666667, 8.3333333 } } },
      { Function = BBMath, Params = { Src1Var = "RangePerStack", Src2Var = "Count", Src1Value = 0, Src2Value = 0, DestVar = "BonusRange",
        MathOp = MO_MULTIPLY } },
      { Function = BBIncStat, Params = { Stat = IncFlatAttackRangeMod, TargetVar = "Owner", DeltaVar = "BonusRange", Delta = 0 } },
    } },
}
