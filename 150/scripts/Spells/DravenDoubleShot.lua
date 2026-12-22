-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Stand Aside: Draven throws his axes along a line (DravenDoubleShotMissile, ExtraSpell1). Every enemy it meets takes Effect1
-- (70/105/140/175/210) + Coefficient (0.5) bonus attack damage physical damage, is knocked aside and slowed by Effect2 (20/25/30/35/40)%
-- for Effect3 (2) s.
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "EDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", Effect = 2 } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -100, MathOp = MO_DIVIDE, DestVarTable = "CharVars", DestVar = "ESlow" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "ESlowDuration", Effect = 3 } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
  -- Two points far out on each side of the throw's line, for the knock aside (DravenDoubleShotMissile): the line of the cast, wherever Draven looks later.
  { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "TargetPos", OutputAngleVar = "ThrowAngle" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1000000, OffsetAngle = 90, OffsetAngleVar = "ThrowAngle", PositionVar = "ESideOne", PositionVarTable = "CharVars" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 1000000, OffsetAngle = -90, OffsetAngleVar = "ThrowAngle", PositionVar = "ESideTwo", PositionVarTable = "CharVars" } },
  -- The axes leave the ground at his feet: all 104 missile packets of Riot's 1.0.0.151 replays have the launch position bit (0x08 of the
  -- cast info) and his own ground position. Without the bit the client starts them at the hand bone.
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos", OverrideCastPosition = true, OverrideCastPosVar = "Owner", SlotType = ExtraSlots, SlotNumber = 0, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}
