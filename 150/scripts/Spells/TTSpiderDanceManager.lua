-- NOT RETAIL. Vilemaw dances along with the champions that dance in front of it (1.0.0.150, the new Twisted Treeline; CharScriptTT_Spiderboss adds this buff).
-- In the 1.0.0.150 files: Vilemaw's clip Dance (TT_Spiderboss.blnd: RAW_Dance_Enter, 3.33 s, then RAW_Dance, 1.47 s; played with Loop, the client loops the second), this buff and
-- TTSpiderDanceToken, both without code, and the blocks BBIfEmoteIs / BBIfEmoteIsNot, which 1.0.0.132 has not.
-- Sources of the rule: LoL wiki, page Vilemaw, revision of 8 November 2012: "Vilemaw has an easter egg where if a champion /dances in front of it, there is
-- a chance Vilemaw will dance along with them"; lolextremegaming.blogspot.com, 20 June 2013: two champions, allies or enemies, that dance near Vilemaw within
-- five seconds of each other make it dance, any damage stops it, and before that Elise's dance alone was enough.
-- Reconstruction: that both ways are 1.0.0.150's (the wiki's "chance" is then who danced); the reach is Vilemaw's attack range (1200); it does not start while it
-- fights; the dance ends after the entrance and five loops. No Riot replay shows the dance (four matches with Vilemaw, 1.0.0.151 and 1.0.0.152).
NonDispellable = true
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "LastLook", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBGetTime, Params = { DestVar = "Now" } },
    { Function = BBIf, Params = { Src1Var = "Dancing", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "DanceEnd", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Dancing", DestVarTable = "InstanceVars", SrcValue = false } },
        { Function = BBStopCurrentOverrideAnimation, Params = { AnimationName = "Dance", TargetVar = "Owner", Blend = true } },
      } },
    } },
    { Function = BBElse, Params = { }, SubBlocks = {
      { Function = BBGetAttackTarget, Params = { UnitVar = "Owner", DestVar = "Held" } },
      { Function = BBIf, Params = { Src1Var = "Held", Src2Var = "Nothing", CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Aggro", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "Dancers", SrcValue = 0 } },
          { Function = BBGetAttackRange150, Params = { UnitVar = "Owner", DestVar = "Range" } },
          { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range",
              Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", BuffNameFilter = "TTSpiderDanceToken", InclusiveBuffFilter = true }, SubBlocks = {
            { Function = BBMath, Params = { Src1Var = "Dancers", Src1Value = 0, Src2Value = 1, DestVar = "Dancers", MathOp = MO_ADD } },
            { Function = BBGetUnitSkinName, Params = { TargetVar = "Unit", DestVar = "Champion" } },
            { Function = BBIf, Params = { Src1Var = "Champion", Value2 = "Elise", CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBMath, Params = { Src1Var = "Dancers", Src1Value = 0, Src2Value = 1, DestVar = "Dancers", MathOp = MO_ADD } },
            } },
          } },
          { Function = BBIf, Params = { Src1Var = "Dancers", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 10.67, DestVar = "DanceEnd", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
            { Function = BBSetVarInTable, Params = { DestVar = "Dancing", DestVarTable = "InstanceVars", SrcValue = true } },
            { Function = BBPlayAnimation, Params = { AnimationName = "Dance", TargetVar = "Owner", ScaleTime = 0, Loop = true, Blend = true, Lock = false } },
          } },
        } },
      } },
    } },
  } },
}
BuffOnTakeDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Dancing", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Dancing", DestVarTable = "InstanceVars", SrcValue = false } },
    { Function = BBStopCurrentOverrideAnimation, Params = { AnimationName = "Dance", TargetVar = "Owner", Blend = true } },
  } },
}
