-- NOT RETAIL. The new Twisted Treeline's speed shrine aura (1.0.0.150; the stub keeps OdinShamanAura's name and flags and preloads
-- tt_speedplat_well.troy, TT_SpeedShrine_Buff and TT_SpeedShrine_Renew). Written as the Crystal Scar's 1.0.0.132 OdinSpeedShrineAura:
-- the shrine's well for both teams, and every champion on the shrine gets the speed buff.
-- Reconstruction: the Crystal Scar aura's 365-unit reach (the 1.0.0.150 shrine floor, the two structure_speed_shrine meshes of
-- LEVELS/Map10/scene/room.nvr, is about 870 by 600 around (7709, 6713)); a champion on it gets a fresh buff every half second, so the
-- bonus starts fading when it leaves.
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "tt_speedplat_well.troy", Flags = 0,
    EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_NEUTRAL, FOWVisibilityRadius = 250, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = true,
    BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.5, TrackTimeVar = "LastTimeExecuted", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 365, Flags = "AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "TT_SpeedShrine_Buff", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
