-- NOT RETAIL. Death Lotus, 1.0.0.150 (kit remade in 1.0.0.145). The globals are the 150 file's (its channel time among them). Built on
-- the 1.0.0.132 Death Lotus script: while Katarina channels, a 0.2 s ticking buff throws a dagger (KatarinaRMis, ExtraSpell1, extra slot 0) at
-- each of the 3 closest enemy champions within 550 (1.0.0.145 notes: the closest 3 champions; 550 is the wiki's range). The 1.0.0.145 notes
-- give the spell's damage over the whole channel; ten volleys share it, so one dagger deals a tenth (KatarinaRMis). Can only be cast with an
-- enemy champion in range, as in 132. Katarina holds Spell4 (the record's AnimationName and AnimationLoopName) for the channel: played
-- locked at the cast and unlocked at either end (RiotZed 4.17 traffic: PlayAnimation flags 5 Spell4, StopAnimation flags 3 at every end).
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars"}},
  {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 550, Flags = "AffectEnemies AffectHeroes ",
    IteratorVar = "Unit", MaximumUnitsToPick = 3, InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
      SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true,
      FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
  }},
}
CanCastBuildingBlocks = {
  {Function = BBSetReturnValue, Params = {SrcValue = false}},
  {Function = BBForEachUnitInTargetAreaRandom, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 550, Flags = "AffectEnemies AffectHeroes ",
    IteratorVar = "Unit", MaximumUnitsToPick = 1, InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBSetReturnValue, Params = {SrcValue = true}},
  }},
}
SelfExecuteBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Spell4", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = true}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaRSound", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false}},
  {Function = BBSetVarInTable, Params = {DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaR", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.1, BuffVarsTable = "NextBuffVars",
    TickRate = 0.2, CanMitigateDuration = false}},
}
ChannelingSuccessStopBuildingBlocks = {
  {Function = BBUnlockAnimation, Params = {OwnerVar = "Owner", Blend = true}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaRSound"}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaR"}},
}
ChannelingCancelStopBuildingBlocks = {
  {Function = BBUnlockAnimation, Params = {OwnerVar = "Owner", Blend = true}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaRSound"}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaR"}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "katarinarsound"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinar"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinarmis"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_deathlotus_success.troy"}},
}
