-- Syndra, Dark Sphere: the sphere landing, and the sphere itself (see SyndraQ.lua). NOT RETAIL: written for Amberline.
-- The sphere is a SyndraSphere minion of Syndra's team that nothing can target; this script is also its buff, which ends its life (a
-- spell that uses the sphere ends the buff). Spheres are found by this buff (AffectUntargetable, BuffNameFilter SyndraQSpell).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "LandPos" } },
  -- 210, not the record's CastRadius (180, the aiming circle). Riot's 1.0.0.1501 and 151 replays: 397 units hit, up to 210 from the sphere, and
  -- 210 also parts the units hit from the ones missed (1 error in 173); no patch note names this radius.
  { Function = BBSetVarInTable, Params = { DestVar = "Radius", SrcValue = 210 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraQ", DataField = "Coefficient" } },
  { Function = BBSetVarInTable, Params = { DestVar = "First", SrcValue = 1 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "LandPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    -- Riot (replay 1.0.0.1501 ac137bec, 132 Dark Spheres): Syndra_Q_hit on every unit hit, and Syndra_Q_hit_first on the first one too.
    { Function = BBIf, Params = { Src1Var = "First", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "First", SrcValue = 0 } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "Syndra_Q_hit_first.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "Syndra_Q_hit.troy", Flags = 0, EffectIDVar = "HitFx",
        TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraQ", Effect = 1, LevelVar = "QLevel" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Hit", SrcVar = "Ratio" } },
    { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 1.15, DestVar = "Damage", MathOp = MO_MULTIPLY } },
        { Function = BBMath, Params = { Src1Var = "Hit", Src1Value = 0, Src2Value = 1.15, DestVar = "Hit", MathOp = MO_MULTIPLY } },
      } },
    } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Hit", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "Syndra_Q5_land.troy", Flags = 0,
        EffectIDVar = "LandFx", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "Syndra_Q_land.troy", Flags = 0,
        EffectIDVar = "LandFx", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "QLevel", DestVarTable = "NextBuffVars", SrcVar = "QLevel" } },
  { Function = BBSetVarInTable, Params = { DestVar = "TeamID", DestVarTable = "NextBuffVars", SrcVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "Seed", Skin = "SyndraSphere", AiScript = "idle.lua", PosVar = "LandPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = false, Placemarker = false, VisibilitySize = 0, DestVar = "Sphere", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "SyndraQ", Effect = 2 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Sphere", AttackerVar = "Attacker", BuffName = "SyndraQSpell",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
-- The sphere the client shows is not the SyndraSphere model but an effect on its root bone: Syndra_DarkSphere_idle (Syndra_DarkSphere5_idle
-- for a rank-5 Dark Sphere), the _Enemy_ name for the other team; Syndra_DarkSphere_TimeWarning near its end and Syndra_SphereOut when it
-- goes (the stub preloads all of them with the bone name). Reconstruction (RiotZed 4.17, MIT): the warning starts 2 s before the end.
-- InstanceVars.Shown = 0 while Force of Will holds the sphere or a spell moves it (the idle effect is off).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "QLevel", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "TeamID", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetVarInTable, Params = { DestVar = "Warned", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcValue = 1 } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Src1VarTable = "InstanceVars", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "spine", TargetBoneName = "root", EffectName = "Syndra_DarkSphere5_idle.troy",
        EffectNameForOtherTeam = "Syndra_DarkSphere5_Enemy_idle.troy", Flags = 0, EffectIDVar = "Idle", EffectIDVarTable = "InstanceVars", EffectID2Var = "Idle2",
        EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWTeamOverrideVarTable = "InstanceVars",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "spine", TargetBoneName = "root", EffectName = "Syndra_DarkSphere_idle.troy",
        EffectNameForOtherTeam = "Syndra_DarkSphere_Enemy_idle.troy", Flags = 0, EffectIDVar = "Idle", EffectIDVarTable = "InstanceVars", EffectID2Var = "Idle2",
        EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWTeamOverrideVarTable = "InstanceVars",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
}
BuffOnUpdateActionsBuildingBlocks = {
  -- A sphere grabbed after its warning gets its time back and is warned of again at the new end (replay 1.0.0.1501 ac137bec, twice).
  { Function = BBIf, Params = { Src1Var = "Warned", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "SyndraQSpell", DestVar = "Left" } },
    { Function = BBIf, Params = { Src1Var = "Left", Value2 = 2, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Warned", DestVarTable = "InstanceVars", SrcValue = 0 } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Warn", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Warn2", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Warned", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Shown", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "SyndraQSpell", DestVar = "Left" } },
      { Function = BBIf, Params = { Src1Var = "Left", Value2 = 2, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Warned", DestVarTable = "InstanceVars", SrcValue = 1 } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "spine", TargetBoneName = "root", EffectName = "Syndra_DarkSphere_TimeWarning.troy",
            EffectNameForOtherTeam = "Syndra_DarkSphere_TimeWarningRed.troy", Flags = 0, EffectIDVar = "Warn", EffectIDVarTable = "InstanceVars", EffectID2Var = "Warn2",
            EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
            UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWTeamOverrideVarTable = "InstanceVars",
            FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Idle2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Warn", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Warn2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Here" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Here", EffectName = "Syndra_SphereOut.troy",
      EffectNameForOtherTeam = "Syndra_SphereOutRed.troy", Flags = 0, EffectIDVar = "Out", EffectIDVarTable = "InstanceVars", EffectID2Var = "Out2",
      EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWTeamOverrideVarTable = "InstanceVars",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetTargetable } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", TargetVar = "Owner", Damage = 9999, DamageType = TRUE_DAMAGE,
      SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 1 } },
}
