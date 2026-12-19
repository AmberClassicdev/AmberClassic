-- Syndra, Scatter the Weak (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Enemies in the cone in front of Syndra (CastConeAngle either side, CastConeDistance long) take Effect1 + Coefficient * AP magic damage and
-- are knocked back to 100 past its end. Dark Spheres in the cone are knocked forward (SyndraEMissile from the sphere, Data*ExtraSpell2:
-- extra slot 1); enemies in their path take the damage if the cone did not already hit them, and are stunned for Effect2 seconds.
-- At rank 5 (Transcendent) the cone is SyndraE5's, 30 degrees either side instead of 20 (LoL Wikia, Syndra, rev 1042211 of 2012-09-30:
-- "Spell width increased by 50%"). Reconstruction (RiotZed 4.17, MIT): the knockback speed (1600) and the sphere's push to 1250 units
-- from Syndra.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Half", DataField = "CastConeAngle" } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Half", SpellName = "SyndraE5", DataField = "CastConeAngle" } },
  } },
  { Function = BBMath, Params = { Src1Var = "Half", Src1Value = 0, Src2Value = -1, DestVar = "MinusHalf", MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reach", DataField = "CastConeDistance" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 100, DestVar = "Knock", MathOp = MO_ADD } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "Unit", OutputAngleVar = "Angle" } },
    { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "Half", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "MinusHalf", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
            DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
            SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "SyndraEDebuff",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
            BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
        { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Knock", OffsetAngle = 0,
              OffsetAngleVar = "Angle", PositionVar = "Destination", PositionVarTable = "NextBuffVars" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "SyndraEBump",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
              BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
        } },
      } },
    } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Sphere", BuffNameFilter = "SyndraQSpell",
      InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "Sphere", OutputAngleVar = "Angle" } },
    { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "Half", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "MinusHalf", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBGetUnitPosition, Params = { UnitVar = "Sphere", PositionVar = "SpherePos" } },
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1250, OffsetAngle = 0, OffsetAngleVar = "Angle",
            PositionVar = "PushEnd" } },
        { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "PushEnd", EndPosVar = "PushEnd",
            OverrideCastPosition = true, OverrideCastPosVar = "SpherePos", SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0,
            OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
            ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        { Function = BBTeleportToPosition, Params = { OwnerVar = "Sphere", CastPositionName = "PushEnd" } },
      } },
    } },
  } },
}
