-- Zyra, Deadly Bloom (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Thorns burst at the target point after a short delay: Effect1 + Coefficient * AP magic damage within CastRadius. A seed within reach
-- (CastRadius + ZyraSeed's CastRadius) becomes a Thorn Spitter (ZyraThorn). The spell is also the buff that times the burst, on a
-- placemarker. Reconstruction (RiotZed 4.17, MIT): the seed reach.
-- The delay is Riot's: the fissure at the cast frame, zyra_Q_cas taken away 0.62 s after it and the burst at 0.65 s (225 casts in the 1.0.0.150 and
-- 152 replays, 0.62 to 0.68). Its effects stand on the ground, bound to nothing; the ring is never removed (0 of 271), it ends by itself. Both times are
-- fixed, not on the marker's 0.26 s pass, so the buff counts them on its own steps (TickRate) and clears itself.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION,
      SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0,
        PositionVar = "TargetPos" } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Burst", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Burst", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Burst", AttackerVar = "Owner", BuffName = "ZyraQFissure",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
      BuffVarsTable = "NextBuffVars", TickRate = 0.03, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
-- Effects: the names the 1.0.0.150 stub of this script preloads (base skin).
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Start", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Elapsed", MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.64, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "ZyraQFissure" } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Elapsed", Value2 = 0.61, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Start", SecondsVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_Q_cas_hellvine.troy", Flags = 0, EffectIDVar = "Fx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_Q_cas.troy", Flags = 0, EffectIDVar = "Fx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "Zyra_QFissure_cas_green.troy", EffectNameForOtherTeam = "Zyra_QFissure_cas_red.troy",
      Flags = 0, EffectIDVar = "Ring", EffectIDVarTable = "InstanceVars", EffectID2Var = "Ring2", EffectID2VarTable = "InstanceVars",
      TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_Q_expire_hellvine.troy", Flags = 0, EffectIDVar = "ExpireFx",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "zyra_Q_expire.troy", Flags = 0, EffectIDVar = "ExpireFx",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Zyra", SrcVar = "Attacker" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "BurstPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZyraQFissure", Effect = 1, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZyraQFissure", DataField = "Coefficient" } },
  -- 260, not the record's CastRadius (220, the aiming circle). Riot's replays: 18 units hit up to 242 (1.0.0.150), 187 up to 259 (1.0.0.146
  -- and 149) and 180 up to 260 (1.0.0.152): the same radius before and after, and no patch note names it.
  { Function = BBSetVarInTable, Params = { DestVar = "Radius", SrcValue = 260 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Zyra", CenterVar = "BurstPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
    { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "zyra_Q_tar_hellvine.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "zyra_Q_tar.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Zyra", CallForHelpAttackerVar = "Zyra", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "SeedRadius", SpellName = "ZyraSeed", DataField = "CastRadius" } },
  { Function = BBMath, Params = { Src1Var = "Radius", Src2Var = "SeedRadius", Src1Value = 0, Src2Value = 0, DestVar = "Reach", MathOp = MO_ADD } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Zyra", CenterVar = "BurstPos", Range = 0, RangeVar = "Reach",
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Seed", BuffNameFilter = "ZyraSeed", InclusiveBuffFilter = true },
      SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Seed", PositionVar = "SeedPos" } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Seed", AttackerVar = "Zyra", BuffName = "ZyraSeed" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Zyra", DestVar = "TeamID" } },
    { Function = BBSpawnMinion, Params = { Name = "ZyraThornPlant", Skin = "ZyraThornPlant", AiScript = "idle.lua", PosVar = "SeedPos", Team = TEAM_NEUTRAL,
        TeamVar = "TeamID", Stunned = false, Rooted = true, Silenced = false, Invulnerable = false, MagicImmune = false, IgnoreCollision = false,
        Placemarker = false, VisibilitySize = 0, DestVar = "Plant", GoldRedirectTargetVar = "Zyra" } },
    -- How it comes up ("up", or a first thorn at once) is its buff's (ZyraThorn).
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Zyra", BuffName = "ZyraThorn", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
