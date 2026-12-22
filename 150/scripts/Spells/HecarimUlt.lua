-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Onslaught of Shadows: Hecarim charges toward the point, 300 to 1000 units away, at 1100 a second (HecarimUltSound, sent as a hidden
-- CombatEnchancer of 2 s as Riot's server sent it, carries the move), and five spectral riders (HecarimUltMissile, ExtraSpell5) run
-- in a V: each enemy they strike takes Effect1 (100/200/300) + Coefficient (0.8) ability power magic damage once. Where Hecarim stops, a shockwave deals Effect3 (50/125/200) +
-- Coefficient2 (0.4) ability power magic damage to the enemies within 300 (CastRadius) and makes them flee for Effect2 (1) s.
-- The rider layout, the landing and the buff are measured on Riot's 1.0.0.151 traffic; the speed is the RiotZed 4.17 kit's; the
-- closer-is-faster flee of 1.0.0.144 is not written. The riders' 0.8 and the shockwave's 0.4 are the 150 record's, which the 150 tooltip reads (@CharAbilityPower@), and LoL Wikia,
-- Hecarim, rev 1449583 (2012-11-05) has the same: "(+ 80% AP)" for the charge, "(+ 40% AP)" for the shockwave (the wiki's V3.8 entry,
-- which gives 0.4 as the ratio replaced then, speaks of the shockwave).
SelfExecuteBuildingBlocks = {
  -- He runs with Spell4 from the cast to the landing (Riot's 1.0.0.150 to 152 replays, 63 of 63; HecarimUltSound.lua gives it back).
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Spell4", OwnerVar = "Owner" } },
  -- Riot's server sent Gragas's gragas_bodySlam_cas.troy on Hecarim at each cast (1.0.0.151 spectator replays: 41 of 41, bound to him,
  -- 0.01 s after the cast); a copied effect, but it is what the players saw.
  { Function = BBSpellEffectCreate, Params = { EffectName = "gragas_bodySlam_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Fx", EffectIDVarTable = "NextBuffVars" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "TargetPos", DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 300, MathOp = MO_MAX, DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 1000, MathOp = MO_MIN, DestVar = "Reach" } },
  -- The charge ends on the clamped point itself. Riot's 1.0.0.151 dashes: 13 clicks between 300 and 1000 units away, all landed within 2 units of
  -- the click; the longer ones ran 997 to 1000 from where he stood. (An earlier reading, 55 short, took the packet's first path point for
  -- his departure; that point is already 0.05 s along the way, 55 units at this speed.)
  -- gragas_bodySlam_cas.troy ends when the charge does: Riot killed it 0.32-0.94 s after making it (full charges) (160 of 160 in the 150/151 replays),
  -- which is the charge's length at 1100 a second (300 to 1000 units). A hidden timer buff with no client script carries the kill.
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 1100, MathOp = MO_DIVIDE, DestVar = "ChargeTime" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimUltFx", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0, DurationVar = "ChargeTime", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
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
  -- Riot's 1.0.0.151 traffic (150/replays/151, 41 casts): five HecarimUltMissile riders in a V behind Hecarim, in his frame (lateral,
  -- forward): the middle one from (0, -25) to (0, 1500), the others from (+-100, -143) to (+-93, 1357) and from (+-201, -287) to (+-186, 1213).
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 25.0, OffsetAngle = 180.00, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1500.0, OffsetAngle = 0.00, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 174.5, OffsetAngle = -145.03, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1360.2, OffsetAngle = -3.92, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 174.5, OffsetAngle = 145.03, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1360.2, OffsetAngle = 3.92, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 350.4, OffsetAngle = -144.99, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1227.2, OffsetAngle = -8.72, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 350.4, OffsetAngle = 144.99, PositionVar = "RiderStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1227.2, OffsetAngle = 8.72, PositionVar = "RiderEnd" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "RiderEnd", EndPosVar = "RiderEnd", OverrideCastPosVar = "RiderStart", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 4, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimUltSound", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 2, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
}
