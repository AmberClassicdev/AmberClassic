-- NOT RETAIL. Void Assault's stealth (1.0.0.150): InstanceVars.MoveSpeed (set by KhazixR). Kha'Zix is stealthed and ghosted, faded to 0.1
-- (the RiotZed public source's 4.17 traffic: a fade to 0.1 at once, popped at the end).
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeed", RequiredVarTable = "InstanceVars"}},
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 0.1, fadeTime = 0, IDVar = "ID", IDVarTable = "InstanceVars"}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetStealthed}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetGhosted}},
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 1, fadeTime = 0.25, IDVar = "ID", IDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetGhosted}},
  {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeed", DeltaVarTable = "InstanceVars",
    Delta = 0}},
}
