-- NOT RETAIL. Mercury Cannon's shred, 1.0.0.150: InstanceVars.Shred (negative, a fraction), set by JaycePassiveRangedAttack.
-- The 150 file of this buff preloads Jarvan IV's two shred effects (jarvandragonstrike_debuff.troy, jarvandragonstrike_hit.troy); Riot's
-- 1.0.0.151 server sent neither on any of 73 adds, so they are not drawn (rule: another champion's effect never sent by Riot is removed).
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Shred", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentArmorMod, TargetVar = "Owner", DeltaVar = "Shred", DeltaVarTable = "InstanceVars", Delta = 0}},
  {Function = BBIncStat, Params = {Stat = IncPercentSpellBlockMod, TargetVar = "Owner", DeltaVar = "Shred", DeltaVarTable = "InstanceVars", Delta = 0}},
}
