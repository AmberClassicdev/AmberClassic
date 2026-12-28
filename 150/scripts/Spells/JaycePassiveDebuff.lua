-- NOT RETAIL. Mercury Cannon's shred, 1.0.0.150: InstanceVars.Shred (negative, a fraction), set by JaycePassiveRangedAttack.
-- The 150 file of this buff preloads Jarvan IV's two shred effects (jarvandragonstrike_debuff.troy, jarvandragonstrike_hit.troy); Riot's
-- 1.0.0.151 server sent neither on any of 73 adds, so they are not drawn (rule: another champion's effect never sent by Riot is removed).
-- The shot that puts it on meets the target's full armor: in Riot's 1.0.0.151 and 152 replays eleven of these hits on champions are exactly the
-- attack damage through the armor from before the debuff, and the armor falls 0.01 to 0.33 s later (86 adds on champions), at the target's next
-- update. So the reduction is in the stats from the target's first update pass after the add, not from the add itself.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Shred", RequiredVarTable = "InstanceVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "ShredNow", DestVarTable = "InstanceVars", SrcValue = 0}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "ShredNow", DestVarTable = "InstanceVars", SrcVar = "Shred", SrcVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentArmorMod, TargetVar = "Owner", DeltaVar = "ShredNow", DeltaVarTable = "InstanceVars", Delta = 0}},
  {Function = BBIncStat, Params = {Stat = IncPercentSpellBlockMod, TargetVar = "Owner", DeltaVar = "ShredNow", DeltaVarTable = "InstanceVars", Delta = 0}},
}
