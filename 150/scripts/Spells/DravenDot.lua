-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Wicked Blades' bleed: InstanceVars.TickDamage physical damage each second for 4 seconds, from Draven (Attacker). Source for the numbers:
-- a guide written at Draven's release (teamliquid.net, "Champion: Draven", June 2012): critical strikes deal 30 + 4 per level bonus physical
-- damage over 4 seconds; the 150 record's Effect1/Effect2 (80-320, 10-26) do not match any 2012 description and are not used.
-- A new bleed does not cut the running one short: each runs its own 4 s (stacks that overlap), so the damage not yet dealt is kept, as
-- the wiki's Draven page of 19 December 2012 describes ("any damage not yet dealt is carried forward"); retail adds it to one bleed
-- whose 4 s restart, so here the old part ends sooner.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TickDamage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_passive_trail.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastTimeExecuted", ExecuteImmediately = false, TimeBetweenExecutions = 1 }, SubBlocks = {
    { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "TickDamage", DamageVarTable = "InstanceVars", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}
