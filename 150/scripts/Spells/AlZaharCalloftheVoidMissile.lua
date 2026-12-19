-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only; the 1.0.0.132 script is older).
-- Call of the Void's projectiles. In 1.0.0.132 each of the two portals' projectiles dealt half the damage (40 / 67.5 / 95 / 122.5 / 150
-- + 40% AP) and a unit between the portals was hit twice. Malzahar/Patch_history V1.0.0.143: "Now deals damage in a single hit rather
-- than two separate hits." Here the first projectile to reach a unit deals the full damage of the spell's data (AlZaharCalloftheVoid
-- Effect1 80 / 135 / 190 / 245 / 300 + 80% AP, the 150 tooltip's figures) and silences a champion for Effect2 (1.4 to 3) s; the
-- second projectile finds the hidden mark it left and does nothing to that unit.
NotSingleTargetSpell = false
DoesntTriggerSpellCasts = false
IsDamagingSpell = true
BuffTextureName = "FallenAngel_DarkBinding.dds"
BuffName = "EzrealEssenceFluxDebuff"
TriggersSpellCasts = true
TargetExecuteBuildingBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "AlZaharCalloftheVoidMissile" }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "AlZaharCalloftheVoidMissile", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = true, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Attacker", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "BaseDamage", Effect = 1, SpellName = "AlZaharCalloftheVoid", LevelVar = "Level" } },
    { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Attacker", DestVar = "AbilityPower" } },
    { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Value = 0.8, MathOp = MO_MULTIPLY, DestVar = "AbilityPowerMod" } },
    { Function = BBMath, Params = { Src1Var = "AbilityPowerMod", Src1Value = 0, Src2Var = "BaseDamage", Src2Value = 0, MathOp = MO_ADD, DestVar = "TotalDamage" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "SilenceDuration", Effect = 2, SpellName = "AlZaharCalloftheVoid", LevelVar = "Level" } },
    { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", Damage = 0, DamageVar = "TotalDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "Silence", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Silence, Duration = 0, DurationVar = "SilenceDuration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "alzaharcallofthevoidmissile" } },
  { Function = BBPreloadSpell, Params = { Name = "silence" } },
}
