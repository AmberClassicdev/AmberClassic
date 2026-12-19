-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- One of Crescent Strike's two trails (see DianaArc): it flies beside the bolt and ends where the bolt explodes; it hits nothing.
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBDistanceBetweenPoints, Params = { Point1Var = "MissilePosition", Point2VarTable = "CharVars", Point2Var = "DianaArcEnd", DestVar = "ToEnd" } },
  { Function = BBIf, Params = { Src1Var = "ToEnd", Value2 = 60, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
  } },
}
