-- Zyra, Rise of the Thorns (passive), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The 150 tooltip (game_buff_tooltip_ZyraPassiveDeathDisplay): "Upon death, Zyra returns to her plant form. After 2 seconds, she can press
-- any ability to fire a Vengeful Thorn, dealing @f1@ true damage to each enemy it strikes. Lasts 8 seconds." Her death becomes a zombie life
-- (BecomeZombie, as the shipped KogMawIcathianSurpriseReady does) that ZyraPQueenOfThorns runs; the thorn is the line spell
-- ZyraPassiveDeathManager (1474 range, 2200 speed, 90 width, zyra_passive_plant_mis.troy in the 150 data; the V1.0.0.153 notes lower
-- these to 1900 and 70). ZyraPassiveDeathMissile, the character's ExtraSpell6, is a copy of Ezreal's Mystic Shot in the 150 data (its
-- display name, missile and preloads are Ezreal's) and is not used.
-- The damage: 99 + 25 per level of hers (124 to 549), as the V1.0.0.153 notes put it ("Damage reduced to 100-440 from 124-549", LoL
-- Wikia, V1.0.0.153) and LoL Wikia, Zyra, rev 1462816 (2012-11-12).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 25, DestVar = "Damage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 99, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "Damage", Index = 1 } },
}
BuffOnDeathBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "BecomeZombie", SrcValue = true } },
  } },
}
BuffOnZombieBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraPQueenOfThorns",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 8, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
-- The plant form leaves her death clip played as Underground (ZyraPQueenOfThorns); her next death is her own again.
BuffOnResurrectBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Death" } },
  -- The plant form faded her body out (ZyraPQueenOfThorns); she comes back seen.
  { Function = BBIf, Params = { Src1Var = "ZyraFaded", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPopCharacterFade, Params = { TargetVar = "Owner", IDVar = "ZyraFadeID", IDVarTable = "CharVars" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraFaded", SrcValue = 0 } },
  } },
}
