-- NOT RETAIL. Ichor of Illumination (item 2048, spell ElixirOfIllumination), a consumable 1.0.0.150 adds with the new Twisted Treeline.
-- The 1.0.0.150 client ships this script as metadata only (the seven lines below). Sources:
--   Patch notes V1.0.0.150, game_item_description_2048 and game_item_tooltip_2048: "Click to Consume: Grants 30-64 Ability Power based
--   on champion level, 15% Cooldown Reduction, and a huge boost to mana and energy regeneration for 4 minutes." (LoL wiki, page Ichor of
--   Illumination, revision of 27 October 2012, says the same.)
-- Written as the shipped 1.0.0.132 elixirs are (PotionOfBrilliance.luaobj): the ability power is fixed at the drink from the champion's
-- level (30 at level 1, 2 more each level: 64 at 18), added as a permanent stat with the cooldown reduction and taken back when the buff
-- ends; a second drink renews the buff; it lasts through death.
-- Reconstruction: no 2012 text gives the "huge boost". It is 3 mana or energy a second here, the 15 per 5 seconds a later client's
-- text states for the same item (RiotZed/Sundial, claim kit.items.batch-c-rules); whether 1.0.0.150 gave that amount is not known.
NotSingleTargetSpell = true
DoesntTriggerSpellCasts = true
BuffTextureName = "2048_Ichor_of_Illumination.dds"
BuffName = "ElixirOfIllumination"
AutoBuffActivateEffect = "PotionofBrilliance_itm.troy"
PersistsThroughDeath = true
NonDispellable = true
OnBuffActivateBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Level", Src1Value = 0, Src2Value = 2, DestVar = "BonusAP", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "BonusAP", Src1Value = 0, Src2Value = 28, DestVar = "BonusAP", DestVarTable = "InstanceVars", MathOp = MO_ADD } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatMagicDamageMod, TargetVar = "Owner", DeltaVar = "BonusAP", DeltaVarTable = "InstanceVars", Delta = 0 } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentPercentCooldownMod, TargetVar = "Owner", Delta = -0.15 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBMath, Params = { Src2Var = "BonusAP", Src2VarTable = "InstanceVars", Src1Value = -1, Src2Value = 0, DestVar = "BonusAP", MathOp = MO_MULTIPLY } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentFlatMagicDamageMod, TargetVar = "Owner", DeltaVar = "BonusAP", Delta = 0 } },
  { Function = BBIncPermanentStat, Params = { Stat = IncPermanentPercentCooldownMod, TargetVar = "Owner", Delta = 0.15 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncFlatPARRegenMod, Params = { PARType = PAR_MANA, TargetVar = "Owner", Delta = 3 } },
  { Function = BBIncFlatPARRegenMod, Params = { PARType = PAR_ENERGY, TargetVar = "Owner", Delta = 3 } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 240, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false } },
}
