-- NOT RETAIL. OrianaIzuna (1.0.0.132 script: the ball's flight for Command: Attack, and the buff on Orianna that seals her four spells while it
-- lasts). Riot's 1.0.0.150 and 1.0.0.151 servers gave W and R back before the ball arrived. In the replicated cast bits (mCanCastBits1) of 419
-- casts of Q in four spectator replays of 150/replays (ef6436cb in 1.0.0.150; 2027a60c, 399c5737 and 7f4591bb in 1.0.0.151; no Orianna
-- change in 151's notes) all four bits fall with the cast, W's and R's come back alone, and Q's and E's come back with the landing. Samples of the
-- bits with W open: 3 of 139 taken 240 to 300 ms before the landing, 30 of 70 from 210 to 240 ms, 499 of 586 in the last 210 ms. The ball of
-- Command: Protect, faster (1850 against 1200), gives the same times (OrianaRedact.lua), so the rule is a time and not a distance.
-- Reconstruction: 0.2 s (the script is in no release), read here as the distance the ball still has to fly, 240 units at its 1200.
-- CharVars.BallLanding tells W (OrianaDissonanceCommand.lua) and R (OrianaSpellSword.lua) where the ball comes down while BallNear is true.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSealSpellSlot", Where = { SpellSlot = 3 },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "BallNear", DestVarTable = "CharVars", SrcValue = false } },
      { Function = BBIf, Params = { Src1Var = "GhostAlive", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetMissilePosFromID, Params = { TargetID = 0, TargetIDVar = "MissileID", TargetIDVarTable = "CharVars", ResultVar = "BallNow",
          ResultVarTable = "InstanceVars" } },
        { Function = BBDistanceBetweenPoints, Params = { Point1Var = "BallNow", Point1VarTable = "InstanceVars", Point2Var = "TargetPos",
          Point2VarTable = "InstanceVars", DestVar = "FlightLeft" } },
        { Function = BBIf, Params = { Src1Var = "FlightLeft", Value2 = 240, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "BallNear", DestVarTable = "CharVars", SrcValue = true } },
          { Function = BBSetVarInTable, Params = { DestVar = "BallLanding", DestVarTable = "CharVars", SrcVar = "TargetPos",
            SrcVarTable = "InstanceVars" } },
        } },
      } },
    } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSealSpellSlot", Where = { SpellSlot = 3 }, Blocks = {
      { Function = BBIf, Params = { Src1Var = "BallNear", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { State = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSealSpellSlot", Where = { SpellSlot = 1 }, Blocks = {
      { Function = BBIf, Params = { Src1Var = "BallNear", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { State = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBSetVarInTable, Params = { DestVar = "BallNear", DestVarTable = "CharVars", SrcValue = false } },
    } },
}
