-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Whirling Death: Draven hurls his axes across the map (DravenR, ExtraSpell2, a bouncing line missile). While they fly the R slot is
-- DravenRDoublecast (each of the two 150 files preloads the other; SpellToggleSlot 4): casting it makes the axes turn back now. The cooldown (Cooldown1-3, read at run
-- time, with cooldown reduction) starts when the axes turn, counted from the cast, as the RiotZed 4.17 kit does.
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "RCastTime" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RCastTime", SrcVar = "RCastTime" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RHits", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RMissile", SrcValue = 0 } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "RDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Floor", Effect = 2 } },
  { Function = BBMath, Params = { Src1Var = "Floor", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "CharVars", DestVar = "RFloor" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RTurned", SrcValue = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenRDoublecast", IsHiddenOnClient = true, BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 40, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  -- The axes start on the ground 250 ahead of him and are aimed at the point 350 ahead, wherever the player clicked: the 38 throws of Riot's
  -- 1.0.0.151 replays, without exception (the 151 notes do not change the spell; Draven is in no 150 replay).
  { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "TargetPos", OutputAngleVar = "ThrowAngle" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 250, OffsetAngle = 0, OffsetAngleVar = "ThrowAngle", PositionVar = "ThrowStart" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 350, OffsetAngle = 0, OffsetAngleVar = "ThrowAngle", PositionVar = "ThrowAim" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "ThrowAim", EndPosVar = "ThrowAim", OverrideCastPosition = true, OverrideCastPosVar = "ThrowStart", SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenRDoublecast", TargetVar = "Owner" } },
  -- The recast is ready 0.75 s after the throw: Riot's 151 server sends SetSpell DravenRDoublecast, then the slot cooldown 0.75 (0x83),
  -- in that order (replay 079770ba, 24/11/2012). A cooldown sent before the SetSpell is the one of the spell being replaced.
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0.75, BroadcastEvent = false } },
}
