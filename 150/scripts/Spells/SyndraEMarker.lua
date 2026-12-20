-- Syndra, Scatter the Weak: a Dark Sphere being pushed (see SyndraE.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The sphere flies to InstanceVars.PushEnd with its trail (Syndra_E_trail, Syndra_E5_trail at rank 5: SyndraEMissile's stub preloads
-- both). The sphere stuns each enemy it passes (within 120 of it, choice): Syndra_E_impact, Effect2 seconds, the damage if the wave did not
-- hit it (SyndraEDebuff), once a cast (SyndraEImmunity). Riot's 1.0.0.1501 server sent no missile with the sphere and this buff as a
-- visible debuff-type buff.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "PushEnd", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "PushSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "TeamID", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "PushEnd", SrcVar = "PushEnd", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "TeamID", SrcVar = "TeamID", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Level", Src1VarTable = "InstanceVars", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_E5_trail.troy", Flags = 0, EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_E_trail.troy", Flags = 0, EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "PushEnd", Speed = 0, SpeedVar = "PushSpeed", SpeedVarTable = "InstanceVars",
      Gravity = 0, MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER,
      MovementOrdersFacing = KEEP_CURRENT_FACING, IdealDistance = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0, TrackTimeVar = "LastScan", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = true }, SubBlocks = {
    { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 120,
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Attacker", BuffName = "SyndraEImmunity" }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "ELevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
            OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
        { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Attacker", BuffName = "SyndraEDebuff" }, SubBlocks = {
          { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraE", Effect = 1, LevelVar = "ELevel" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraE", DataField = "Coefficient" } },
          { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
          { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
              DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
              SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
          -- The wave that reaches it afterwards does not strike it again (choice).
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "SyndraEDebuff",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
              BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "Syndra_E_impact.troy", Flags = 0, EffectIDVar = "ImpactFx",
            TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
            FacesTarget = false } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Stun", SpellName = "SyndraE", Effect = 2, LevelVar = "ELevel" } },
        { Function = BBApplyStun, Params = { AttackerVar = "Attacker", TargetVar = "Unit", Duration = 0, DurationVar = "Stun" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "SyndraEImmunity",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
            BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
}
