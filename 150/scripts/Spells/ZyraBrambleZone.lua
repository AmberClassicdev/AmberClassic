-- Zyra, Stranglethorns (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A thicket at the target point (CastRadius): enemies inside take Effect3 + Coefficient * AP magic damage as it grows, and 2 s later those
-- still inside are knocked up for 1 s (ZyraBrambleZoneKnockUp). Zyra's plants inside shoot faster while it stands (ZyraPlantEnrage).
-- Reconstruction (release notes of V1.0.0.148 as remembered, RiotZed 4.17): the 2 s delay and the 1 s knock-up; Effect1, Effect2, Effect4
-- and Effect5 are not used: no source of the time says what they are. The spell is also the thicket's buff, on a placemarker.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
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
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Thicket", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Thicket", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 3, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "TargetPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Thicket", AttackerVar = "Owner", BuffName = "ZyraBrambleZone",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
-- The thicket: its plants are enraged while it stands, and its end lifts the enemies inside.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "ZyraBrambleZone", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
      Flags = "AffectFriends AffectMinions ", IteratorVar = "Plant", BuffNameFilter = "ZyraThorn", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Attacker", BuffName = "ZyraPlantEnrage",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
        Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
      Flags = "AffectFriends AffectMinions ", IteratorVar = "Plant", BuffNameFilter = "ZyraGraspingPlant", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Attacker", BuffName = "ZyraPlantEnrage",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
        Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "ZyraBrambleZone", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "ZyraBrambleZoneKnockUp",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
