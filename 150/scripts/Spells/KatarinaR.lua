-- NOT RETAIL. Death Lotus, 1.0.0.150 (kit remade in 1.0.0.145). The globals are the 150 file's (its channel time among them). Built on
-- the 1.0.0.132 Death Lotus script: while Katarina channels, a 0.2 s ticking buff throws a dagger (KatarinaRMis, ExtraSpell1, extra slot 0) at
-- each of the 3 closest enemy champions within 550 (1.0.0.145 notes: the closest 3 champions; 550 is the wiki's range). The 1.0.0.145 notes
-- give the spell's damage over the whole channel; ten volleys share it, so one dagger deals a tenth (KatarinaRMis). Can only be cast with an
-- enemy champion in range, as in 132. Riot's 1.0.0.150/151 replays (83 casts): no PlayAnimation with the cast (the client plays the
-- record's Spell4 itself), no KatarinaR buff on the wire (hidden here), and katarina_deathlotus_success.troy with
-- Katarina_deathLotus_empty.troy when the channel runs to its end (about 2.15 s), never when it is cut short.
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
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaRSound", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false}},
  {Function = BBSetVarInTable, Params = {DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaR", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.1, BuffVarsTable = "NextBuffVars",
    TickRate = 0.2, CanMitigateDuration = false, IsHiddenOnClient = true}},
}
ChannelingSuccessStopBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_deathlotus_success.troy", Flags = 0, EffectIDVar = "Success",
    TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaRSound"}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaR"}},
}
ChannelingCancelStopBuildingBlocks = {
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaRSound"}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaR"}},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "katarinarsound"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinar"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinarmis"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_deathlotus_success.troy"}},
}
