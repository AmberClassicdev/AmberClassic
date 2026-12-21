-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Blade Waltz: Fiora strikes Effect1 (5) times, untargetable and unable to move, attack or cast meanwhile (FioraDanceStatus). Each strike
-- is a cast of FioraDanceStrike (ExtraSpell2 of the 150 record: a spell on Fiora herself, clip Spell4a, OverrideCastTime 0.3): Fiora is put
-- beside the unit, the strike is cast, and it lands when its 0.3 s cast time has passed (FioraDanceStrike), which casts the next one. That
-- chain is the RiotZed 4.17 kit's reading; the 150 server's own calls are not in the client. The first strike is on the target; the next on
-- a random enemy champion within 650 of her (the tooltip: "striking random champions"); the last returns to the first target
-- when it lives within 800. Each strike deals Effect2 (160/330/500) + 1.15 bonus attack damage physical damage; a unit struck before takes
-- Effect3 (25)%. The ratio is 1.15, the figure of Riot's tooltip (replays 787ad450, 8356812b: Blade Waltz's (+@f1@) is 1.15 bonus AD); the
-- wiki's patch history (wiki.leagueoflegends.com/en-us/Fiora/Patch_history) says 120% until V4.20; the 150 record's Coefficient (0.75) is not the tooltip's ratio (its @f1@ is
-- script-computed). The 800 is a judgement.
-- The 650 is measured: in 111 intermediate hops of Riot's 150/151/152 replays (CastSpellAns positions of FioraDanceStrike) 95% are
-- under 565 and the longest reach 609-634, which the record's CastRange 400 (the first target's range) cannot give. The 800 is a judgement.
-- fiora_dance_cas.troy is FioraDanceStatus's (its 150 file preloads it).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "FioraDanceStrikes", Effect = 1 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 2 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 1.15, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "FioraDanceDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Repeat", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "Repeat", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "CharVars", DestVar = "FioraDanceRepeat" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "FioraDanceFirst", SrcVar = "Target" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "FioraDanceRange", SrcValue = 650 } },
  { Function = BBMath, Params = { Src1Var = "FioraDanceStrikes", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 0.4, MathOp = MO_MULTIPLY, DestVar = "Duration" } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "Duration" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDanceStatus", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
  { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "Target" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Victim", PositionVar = "VictimPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "VictimPos", DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 50, MathOp = MO_SUBTRACT, DestVar = "Reach" } },
  { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Reach" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "StrikePos" } },
  { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "StrikePos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "FioraDanceVictim", SrcVar = "Victim" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "DanceLevel" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", PosVar = "StrikePos", EndPosVar = "StrikePos", SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0, OverrideForceLevelVar = "DanceLevel", OverrideCoolDownCheck = true, FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
  { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4c", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4d", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4e", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
}
