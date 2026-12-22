-- Lulu, Whimsy on an ally (see LuluW.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Speed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Power", RequiredVarTable = "InstanceVars" } },
  -- On herself she runs with Run3, set in the cast's frame (Riot's 1.0.0.150 to 152 replays: 114 of 117); LuluPassiveRun.lua takes it off.
  { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Attacker", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run3", OwnerVar = "Owner" } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", DeltaVarTable = "InstanceVars",
      Delta = 0 } },
  { Function = BBIncStat, Params = { Stat = IncFlatMagicDamageMod, TargetVar = "Owner", DeltaVar = "Power", DeltaVarTable = "InstanceVars",
      Delta = 0 } },
}
