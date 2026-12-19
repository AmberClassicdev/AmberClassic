-- NOT RETAIL. DesperatePower (1.0.0.132 script: Ryze's ultimate and its buff) with the 1.0.0.139 change "New Effect: Grants 35 / 45 / 55
-- movement speed on cast." (Ryze's patch history on the League of Legends wiki; the 1.0.0.150 tooltip: "gaining @Effect2Amount@% Spell Vamp,
-- and @Effect4Amount@ Movement Speed ... for @Effect3Amount@ seconds", Effect4 35 / 45 / 55 in the 1.0.0.150 spell data). The buff carries the
-- flat movement speed beside its spell vamp, for its whole duration. The passive mana it lost in the same patch is Patches/CharScriptRyze.lua.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "Vamp", DestVarTable = "NextBuffVars" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBSetVarInTable, Params = { DestVar = "MoveSpeed", DestVarTable = "NextBuffVars", SrcValueByLevel = { 35, 45, 55 } } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncPercentSpellVampMod" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBIncStat, Params = { Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeed", DeltaVarTable = "InstanceVars", Delta = 0 } },
    } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncPercentSpellVampMod" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBIncStat, Params = { Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeed", DeltaVarTable = "InstanceVars", Delta = 0 } },
    } },
}
