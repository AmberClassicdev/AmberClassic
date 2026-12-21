-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). CharScriptDarius adds this buff and does
-- the bleeding (DariusHemo, DariusHemoInternal); it only carries the passive's tooltip numbers. Riot's 1.0.0.150/151 replays, Darius's
-- buff slot 2: @f1@ = the bleed's base by level (12, 15, 18 ... 36, CharVars.HemoBase) and @f2@ = 0.3 bonus attack damage (4 at the start
-- of the game, 8 and 12 after items). Without these writes the client shows 0.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "HemoBase", ValueVarTable = "CharVars", Index = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.3, MathOp = MO_MULTIPLY, DestVar = "HemoBonus" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "HemoBonus", Index = 2 } },
}
