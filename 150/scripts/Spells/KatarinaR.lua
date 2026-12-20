-- NOT RETAIL. Death Lotus, 1.0.0.150 (kit remade in 1.0.0.145). The globals are the 150 file's (its channel time among them). Built on
-- the 1.0.0.132 Death Lotus script: while Katarina channels, a 0.2 s ticking buff throws a dagger (KatarinaRMis, ExtraSpell1, extra slot 0) at
-- each of the 3 closest enemy champions within 550 (1.0.0.145 notes: the closest 3 champions; 550 is the wiki's range). The 1.0.0.145 notes
-- give the spell's damage over the whole channel; ten volleys share it, so one dagger deals a tenth (KatarinaRMis). Can only be cast with an
-- enemy champion in range, as in 132. Riot's 1.0.0.150/151 replays (83 casts): no PlayAnimation with the cast (the client plays the
-- record's Spell4 itself), no KatarinaR buff on the wire (hidden here), and katarina_deathlotus_success.troy with
-- Katarina_deathLotus_empty.troy when the channel runs to its end (about 2.15 s), never when it is cut short.
-- One volley. Riot's 1.0.0.151 traffic (28 casts, 28 more inside other casts' windows; no 1.0.0.151 note on Death Lotus but its damage):
-- every 0.2 s from the moment the channel buff starts (ten volleys on a full channel, the first with KatarinaRSound), Riot's server spawned a
-- TestCubeRender10Vision 175 in front of Katarina (the same point for the whole channel; the cube dies about 0.43 s later) and fired
-- KatarinaRTrigger (ExtraSpell4, extra slot 3) at it, with or without an enemy in range; then KatarinaRMis at each of the 3 closest enemy
-- champions, then one KatarinaRTriggerSound (ExtraSpell2, extra slot 1) at the first of them. The two trigger records carry no hit of their own
-- (HaveHitEffect off, no damage in their scripts). The cube's 0.4 s timer is a choice (Riot: 0.43 s from spawn to death).
local Volley = {
  {Function = BBSetVarInTable, Params = {DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars"}},
  {Function = BBSetVarInTable, Params = {DestVar = "TriggerPos", SrcVar = "TriggerPos", SrcVarTable = "InstanceVars"}},
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
  {Function = BBSpawnMinion, Params = {Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TriggerPos",
    Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
    IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "TriggerCube", GoldRedirectTargetVar = "Owner"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "TriggerCube", AttackerVar = "Owner", BuffName = "ExpirationTimer",
    BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.4,
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "TriggerCube", PosVar = "TriggerPos", EndPosVar = "TriggerPos",
    OverrideCastPosition = false, SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
    OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
    UpdateAutoAttackTimer = false}},
  {Function = BBSetVarInTable, Params = {DestVar = "Daggers", SrcValue = 0}},
  {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 550, Flags = "AffectEnemies AffectHeroes ",
    IteratorVar = "Unit", MaximumUnitsToPick = 3, InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
      SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true,
      FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
    {Function = BBIf, Params = {Src1Var = "Daggers", Value2 = 0, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "SoundTarget", SrcVar = "Unit"}},
    }},
    {Function = BBMath, Params = {Src1Var = "Daggers", Src1Value = 0, Src2Value = 1, DestVar = "Daggers", MathOp = MO_ADD}},
  }},
  {Function = BBIf, Params = {Src1Var = "Daggers", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "SoundTarget", PosVar = "Owner", EndPosVar = "Owner",
      OverrideCastPosition = false, SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false}},
  }},
}
OnBuffActivateBuildingBlocks = Volley
BuffOnUpdateActionsBuildingBlocks = Volley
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
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 175, OffsetAngle = 0, PositionVar = "TriggerPos"}},
  {Function = BBSetVarInTable, Params = {DestVar = "TriggerPos", DestVarTable = "NextBuffVars", SrcVar = "TriggerPos"}},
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
  {Function = BBPreloadSpell, Params = {Name = "katarinartrigger"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinartriggersound"}},
  {Function = BBPreloadCharacter, Params = {Name = "testcuberender10vision"}},
  {Function = BBPreloadSpell, Params = {Name = "expirationtimer"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_deathlotus_success.troy"}},
}
