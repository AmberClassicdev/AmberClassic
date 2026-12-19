-- NOT RETAIL. Mercury Cannon's shred, 1.0.0.150: InstanceVars.Shred (negative, a fraction), set by JaycePassiveRangedAttack.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Shred", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentArmorMod, TargetVar = "Owner", DeltaVar = "Shred", DeltaVarTable = "InstanceVars", Delta = 0}},
  {Function = BBIncStat, Params = {Stat = IncPercentSpellBlockMod, TargetVar = "Owner", DeltaVar = "Shred", DeltaVarTable = "InstanceVars", Delta = 0}},
}
