-- NOT RETAIL. OrianaRedact (1.0.0.132 script: the ball's flight for Command: Protect): W and R come back 0.2 s before the ball reaches its unit, as
-- Riot's 1.0.0.150 and 1.0.0.151 servers did (121 casts of E in the replays named in OrianaIzuna.lua; samples of the cast bits with W open: 1 of 44
-- taken 230 ms or more before the arrival, 7 of 20 from 190 to 230 ms, 106 of 121 in the last 190 ms). Reconstruction: 0.2 s, read as 370 units at
-- the ball's 1850. No replay shows W or R cast in that window, so where they land is a reconstruction too: at the unit the ball is flying to, as
-- Command: Attack's land where its ball comes down.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSealSpellSlot", Where = { SpellSlot = 3 },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "BallNear", DestVarTable = "CharVars", SrcValue = false } },
      { Function = BBIf, Params = { Src1Var = "GhostAlive", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetMissilePosFromID, Params = { TargetID = 0, TargetIDVar = "MissileID", TargetIDVarTable = "CharVars", ResultVar = "BallNow",
          ResultVarTable = "InstanceVars" } },
        { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000,
          Flags = "AffectFriends AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "OrianaRedactTarget",
          InclusiveBuffFilter = true }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
          { Function = BBDistanceBetweenPoints, Params = { Point1Var = "BallNow", Point1VarTable = "InstanceVars", Point2Var = "UnitPos",
            DestVar = "FlightLeft" } },
          { Function = BBIf, Params = { Src1Var = "FlightLeft", Value2 = 370, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "BallNear", DestVarTable = "CharVars", SrcValue = true } },
            { Function = BBSetVarInTable, Params = { DestVar = "BallLanding", DestVarTable = "CharVars", SrcVar = "UnitPos" } },
          } },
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
