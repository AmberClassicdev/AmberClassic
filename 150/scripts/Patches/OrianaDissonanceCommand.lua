-- NOT RETAIL. OrianaDissonanceCommand (1.0.0.132 script, Command: Dissonance) pressed while the ball still flies, which the last 0.2 s of the flight
-- allow (OrianaIzuna.lua): it takes effect at once where the ball comes down. In Riot's 1.0.0.150 replay ef6436cb, six casts of W in flight (6 to
-- 131 ms before the landing; their Q at 668.86, 866.52, 1049.31, 1511.04, 1521.28 and 1895.84 s) put OrianaDissonance_cas_green at the point of
-- the Oriana_Izuna_nova that follows, the landing point; at 668.86, 1511.04 and 1895.84 s the damage and OrianaSlow leave with W's cast answer. The
-- 132 script knows only a ball that has landed and a ball on Orianna.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "OrianaDissonance_cas_green.troy" },
    Before = {
      { Function = BBIf, Params = { Src1Var = "BallNear", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "TargetPos", SrcVar = "BallLanding", SrcVarTable = "CharVars" } },
      } },
    } },
}
