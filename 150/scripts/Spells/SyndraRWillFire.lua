-- Syndra, Unleashed Power: the volley, on Syndra (see SyndraR.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Riot's traffic (51 casts, replays 1.0.0.150, 151 and 152): the first shot at 0.25 s, from where the first of her three spheres landed; in the
-- same frame the other two become real Dark Spheres on their landing points. Then one shot every 0.13 s, always the Dark Sphere nearest to
-- Syndra within SyndraR's CastRadius, hers and those already on the ground alike, which is spent. At 0.5 s Syndra_R_ready plays on those of
-- her two that still wait. A sphere that has dropped beside the target is not fired again (three shots plus the spheres on the ground at the
-- cast in 34 of the 38 casts where those can be counted); SyndraRBounce marks it. Ends after seven shots, when no sphere is left, or when the target or Syndra dies.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Victim", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "RLevel", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Fired", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Spread1", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Spread2", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Spread3", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Announced", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBGetTime, Params = { DestVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.12, DestVar = "LastShot", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.5, DestVar = "AnnounceAt", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "Announced", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetTime, Params = { DestVar = "Now" } },
    { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "AnnounceAt", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Announced", DestVarTable = "InstanceVars", SrcValue = 1 } },
      { Function = BBSetVarInTable, Params = { DestVar = "Lying", SrcVar = "Waiting2", SrcVarTable = "InstanceVars" } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Lying", AttackerVar = "Owner", BuffName = "SyndraQSpell" }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Lying", EffectName = "Syndra_R_ready.troy", Flags = 0, EffectIDVar = "ReadyFx",
            TargetObjectVar = "Lying", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBSetVarInTable, Params = { DestVar = "Lying", SrcVar = "Waiting3", SrcVarTable = "InstanceVars" } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Lying", AttackerVar = "Owner", BuffName = "SyndraQSpell" }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Lying", EffectName = "Syndra_R_ready.troy", Flags = 0, EffectIDVar = "ReadyFx",
            TargetObjectVar = "Lying", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
  } },
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.13, TrackTimeVar = "LastShot", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = false }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "Victim", SrcVarTable = "InstanceVars" } },
    { Function = BBSetVarInTable, Params = { DestVar = "RLevel", SrcVar = "RLevel", SrcVarTable = "InstanceVars" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "Victim", CompareOp = CO_IS_DEAD }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_DEAD }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "From", SrcVar = "Spread1", SrcVarTable = "InstanceVars" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 1 } },
        { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
            OwnerVar = "Owner", Function = GetSlotSpellLevel } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "SyndraQ", Effect = 2 } },
        { Function = BBSetVarInTable, Params = { DestVar = "SpreadPos", SrcVar = "Spread2", SrcVarTable = "InstanceVars" } },
        { Function = BBSetVarInTable, Params = { DestVar = "QLevel", DestVarTable = "NextBuffVars", SrcVar = "QLevel" } },
        { Function = BBSetVarInTable, Params = { DestVar = "TeamID", DestVarTable = "NextBuffVars", SrcVar = "TeamID" } },
        { Function = BBSpawnMinion, Params = { Name = "Seed", Skin = "SyndraSphere", AiScript = "idle.lua", PosVar = "SpreadPos",
            Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
            IgnoreCollision = false, Placemarker = false, VisibilitySize = 0, DestVar = "Waiting", GoldRedirectTargetVar = "Owner" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Waiting", AttackerVar = "Owner", BuffName = "SyndraQSpell",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
            DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        { Function = BBSetVarInTable, Params = { DestVar = "Waiting2", DestVarTable = "InstanceVars", SrcVar = "Waiting" } },
        { Function = BBSetVarInTable, Params = { DestVar = "SpreadPos", SrcVar = "Spread3", SrcVarTable = "InstanceVars" } },
        { Function = BBSetVarInTable, Params = { DestVar = "QLevel", DestVarTable = "NextBuffVars", SrcVar = "QLevel" } },
        { Function = BBSetVarInTable, Params = { DestVar = "TeamID", DestVarTable = "NextBuffVars", SrcVar = "TeamID" } },
        { Function = BBSpawnMinion, Params = { Name = "Seed", Skin = "SyndraSphere", AiScript = "idle.lua", PosVar = "SpreadPos",
            Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
            IgnoreCollision = false, Placemarker = false, VisibilitySize = 0, DestVar = "Waiting", GoldRedirectTargetVar = "Owner" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Waiting", AttackerVar = "Owner", BuffName = "SyndraQSpell",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
            DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        { Function = BBSetVarInTable, Params = { DestVar = "Waiting3", DestVarTable = "InstanceVars", SrcVar = "Waiting" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBGetSpellEffect, Params = { DestVar = "Gather", SpellName = "SyndraR", DataField = "CastRadius" } },
        { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Gather",
            Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Sphere", MaximumUnitsToPick = 14,
            BuffNameFilter = "SyndraQSpell", InclusiveBuffFilter = true }, SubBlocks = {
          { Function = BBIf, Params = { Src1Var = "Ready", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBIfNotHasBuff, Params = { OwnerVar = "Sphere", CasterVar = "Owner", BuffName = "SyndraRBounce" }, SubBlocks = {
              { Function = BBGetUnitPosition, Params = { UnitVar = "Sphere", PositionVar = "From" } },
              { Function = BBSpellBuffRemove, Params = { TargetVar = "Sphere", AttackerVar = "Owner", BuffName = "SyndraQSpell" } },
              { Function = BBSetVarInTable, Params = { DestVar = "Ready", SrcValue = 1 } },
            } },
          } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Ready", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Victim", PosVar = "Victim", EndPosVar = "Victim",
            OverrideCastPosition = true, OverrideCastPosVar = "From", SlotNumber = 3, SlotType = ExtraSlots, OverrideForceLevel = 0,
            OverrideForceLevelVar = "RLevel", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
            ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        { Function = BBMath, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Fired",
            DestVarTable = "InstanceVars", MathOp = MO_ADD } },
        { Function = BBIf, Params = { Src1Var = "Fired", Src1VarTable = "InstanceVars", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
        } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
  } },
}
