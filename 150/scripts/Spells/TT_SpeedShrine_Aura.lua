-- NOT RETAIL. The new Twisted Treeline's speed shrine aura (1.0.0.150; the stub keeps OdinShamanAura's name and flags and preloads
-- tt_speedplat_well.troy, TT_SpeedShrine_Buff and TT_SpeedShrine_Renew). Written as the Crystal Scar's 1.0.0.132 OdinSpeedShrineAura:
-- the shrine's well, one effect for each team (SpecificTeamOnly TEAM_ORDER then TEAM_CHAOS, as OdinSpeedShrineAura creates its
-- odin_shrine_time.troy: a single effect for no team in particular was sent to nobody, and the shrine was not drawn in game, 19 December
-- 2026), and every champion on the shrine gets the speed buff. The effect names no unit (TargetObjectVar Nothing) and each team is its own
-- effect's fog-of-war team: the shrine's cube is never shown to a client, and the engine drops an effect that names a unit no client holds.
-- Reconstruction: that the well is drawn for a team that has no sight of the shrine (a fixture of the map, as its floor is).
-- Reconstruction: the Crystal Scar aura's 365-unit reach (the 1.0.0.150 shrine floor, the two structure_speed_shrine meshes of
-- LEVELS/Map10/scene/room.nvr, is about 870 by 600 around (7709, 6713)); a champion on it gets a fresh buff every half second, so the
-- bonus starts fading when it leaves.
OnBuffActivateBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "tt_speedplat_well.troy", Flags = 0,
    EffectIDVar = "ParticleOrder", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_ORDER,
    UseSpecificUnit = false, FOWTeam = TEAM_ORDER, FOWVisibilityRadius = 250, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = true,
    BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "tt_speedplat_well.troy", Flags = 0,
    EffectIDVar = "ParticleChaos", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_CHAOS,
    UseSpecificUnit = false, FOWTeam = TEAM_CHAOS, FOWVisibilityRadius = 250, SendIfOnScreenOrDiscard = false, PersistsThroughReconnect = true,
    BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ParticleOrder", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ParticleChaos", EffectIDVarTable = "InstanceVars" } },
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
