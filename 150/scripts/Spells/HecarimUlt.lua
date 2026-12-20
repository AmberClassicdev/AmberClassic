-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Onslaught of Shadows: Hecarim charges toward the point, 300 to 1000 units at 1100 a second (HecarimUltSound carries the move), and
-- three spectral riders (HecarimUltMissile, ExtraSpell5) run 1650 units side by side, 140 apart: each enemy they strike takes Effect1
-- (100/200/300) + Coefficient (0.8) ability power magic damage once. Where Hecarim stops, a shockwave deals Effect3 (50/125/200) +
-- Coefficient2 (0.4) ability power magic damage to the enemies within 300 (CastRadius) and makes them flee for Effect2 (1) s.
-- Reconstruction: the reach, the speed and the rider layout are the RiotZed 4.17 kit's; the closer-is-faster flee of 1.0.0.144 is not
-- written. The riders' 0.8 and the shockwave's 0.4 are the 150 record's, which the 150 tooltip reads (@CharAbilityPower@), and LoL Wikia,
-- Hecarim, rev 1449583 (2012-11-05) has the same: "(+ 80% AP)" for the charge, "(+ 40% AP)" for the shockwave (the wiki's V3.8 entry,
-- which gives 0.4 as the ratio replaced then, speaks of the shockwave).
SelfExecuteBuildingBlocks = {
  -- Riot's server sent Gragas's gragas_bodySlam_cas.troy on Hecarim at each cast (1.0.0.151 spectator replays: 41 of 41, bound to him,
  -- 0.01 s after the cast); a copied effect, but it is what the players saw.
  { Function = BBSpellEffectCreate, Params = { EffectName = "gragas_bodySlam_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "TargetPos", DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 300, MathOp = MO_MAX, DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 1000, MathOp = MO_MIN, DestVar = "Reach" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "Landing" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Landing", SrcVar = "Landing" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Rider", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "RiderBonus" } },
  { Function = BBMath, Params = { Src1Var = "Rider", Src1Value = 0, Src2Var = "RiderBonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "RiderDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Wave", Effect = 3 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio2", Coefficient = 2 } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio2", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "WaveBonus" } },
  { Function = BBMath, Params = { Src1Var = "Wave", Src1Value = 0, Src2Var = "WaveBonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "NextBuffVars", DestVar = "WaveDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "FearDuration", Effect = 2 } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "Level" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 140, OffsetAngle = -90, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1655.9, OffsetAngle = -4.850, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1650.0, OffsetAngle = 0.000, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 140, OffsetAngle = 90, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1655.9, OffsetAngle = 4.850, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimUltSound", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
}
