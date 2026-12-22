-- Zombie Brand's run (skin 4). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Brand for the whole game (Patches/CharScriptBrand.lua). The 1.0.0.150 character script preloads BrandPassiveRunspeed, an empty
-- stub in the client; the clips are in the skin's 1.0.0.150 blend file. The layout is RengarRunSpeed.lua's.
-- Riot's servers (one 1.0.0.151 replay with the skin; the 151 notes change nothing of his but Pyroclasm's bounces; six replays with other
-- skins never replace his run): the plain run up to 366.8 movement speed, a fast one from 386.9; no speed between the two was seen, so
-- 386.9 is the lowest speed proven. The fast run is Run_Chase while an enemy champion his team sees is in front of him within 1400
-- (2208 of 2221 moments agree), Run_fast otherwise.
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "BrandSkin" } },
  { Function = BBIf, Params = { Src1Var = "BrandSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
    { Function = BBIf, Params = { Src1Var = "MS", Value2 = 386.9, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Seen", SrcValue = 0 } },
      { Function = BBForNClosestVisibleUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 1400, Flags = "AffectEnemies AffectHeroes ",
          IteratorVar = "Unit", InclusiveBuffFilter = true, MaximumUnitsToPick = 10 }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Unit", CompareOp = CO_IS_TARGET_IN_FRONT_OF_ME }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "Seen", SrcValue = 1 } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Seen", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 3, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 3 } },
          { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run_Chase", OwnerVar = "Owner" } },
        } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
          { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run_fast", OwnerVar = "Owner" } },
        } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
        { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
      } },
    } },
  } },
}
