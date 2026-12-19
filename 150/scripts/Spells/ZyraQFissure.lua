-- Zyra, Deadly Bloom (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Thorns burst at the target point after a short delay: Effect1 + Coefficient * AP magic damage within CastRadius. A seed within reach
-- (CastRadius + ZyraSeed's CastRadius) becomes a Thorn Spitter (ZyraThorn). The spell is also the buff that times the burst, on a
-- placemarker. Reconstruction (RiotZed 4.17, MIT): the 0.5 s delay and the seed reach.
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
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Zyra", SrcVar = "Attacker" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "BurstPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZyraQFissure", Effect = 1, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZyraQFissure", DataField = "Coefficient" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "ZyraQFissure", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Zyra", CenterVar = "BurstPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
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
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Zyra", BuffName = "ZyraThorn", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
