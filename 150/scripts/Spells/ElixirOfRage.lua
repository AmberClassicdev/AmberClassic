-- NOT RETAIL. Ichor of Rage (item 2040, spell ElixirOfRage), a consumable 1.0.0.150 adds with the new Twisted Treeline. The 1.0.0.150
-- client ships this script as metadata only (the seven lines below). Sources:
--   Patch notes V1.0.0.150 and game_item_description_2040: "Click to Consume: Grants 20-42 Attack Damage based on champion level,
--   20-42% Attack Speed based on champion level, and 15% increased damage to Turrets for 4 minutes." (LoL wiki, page Ichor of Rage,
--   revision of 10 November 2012, says the same; the 150 client's game_item_tooltip_2040 still reads "20-40".)
-- Written as the shipped 1.0.0.132 elixirs are (PotionOfBrilliance.luaobj): the amounts are fixed at the drink from the champion's level,
-- added as permanent stats and taken back when the buff ends; a second drink renews the buff; it lasts through death.
-- The amounts are Riot's: 19 + 1.19 per level, attack speed the same in percent (20.19 at level 1, 40.42 at level 18, the "20-40" of the client
-- text). 1.0.0.151 replays, whose patch notes do not mention the Ichor: 38.04 and 38% at level 16, 40.42 and 40.4% at level 18 (Kha'Zix; Kog'Maw
-- 40.42 on a first drink, 44.46 = 40.42 x 1.1 on a second one).
-- Reconstruction: the 15% is applied to every damage the drinker deals to a turret.
NotSingleTargetSpell = true
DoesntTriggerSpellCasts = true
BuffTextureName = "2040_Ichor_of_Rage.dds"
BuffName = "ElixirOfRage"
AutoBuffActivateEffect = "PotionofGiantStrength_itm.troy"
PersistsThroughDeath = true
NonDispellable = true
OnBuffActivateBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 1.19, DestVar = "BonusAD", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 19, DestVar = "BonusAD", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0.01, DestVar = "BonusAS", DestVarTable = "InstanceVars", MathOp = MO_MULTIPLY } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatPhysicalDamageMod, TargetVar = "Owner", DeltaVar = "BonusAD", DeltaVarTable = "InstanceVars", Delta = 0 } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "BonusAS", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBMath, Params = { Src2Var = "BonusAD", Src2VarTable = "InstanceVars", Src1Value = -1, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src2Var = "BonusAS", Src2VarTable = "InstanceVars", Src1Value = -1, Src2Value = 0, DestVar = "BonusAS", MathOp = MO_MULTIPLY } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatPhysicalDamageMod, TargetVar = "Owner", DeltaVar = "BonusAD", Delta = 0 } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "BonusAS", Delta = 0 } },
}
BuffOnPreDealDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_TURRET }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Value = 1.15, DestVar = "DamageAmount", MathOp = MO_MULTIPLY } },
  } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 240, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false } },
}
