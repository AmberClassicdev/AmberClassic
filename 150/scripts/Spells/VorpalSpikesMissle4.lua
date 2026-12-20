-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its flags only; the 1.0.0.132 server release has
-- VorpalSpikesMissle alone).
-- Vorpal Spikes, spike record 4 of 6 (Chogath ExtraSpell4): the same volley as VorpalSpikesMissle on a wider line, fired when Feast has
-- made Cho'Gath bigger (Patches/CharScriptChogath.lua picks the record). The blocks are the 132 script's: VorpalSpikes' Effect1
-- (20/35/50/65/80) + its Coefficient (0.3) ability power as area magic damage to each enemy the line crosses.
NotSingleTargetSpell = true
DoesntBreakShields = true
DoesntTriggerSpellCasts = true
IsDamagingSpell = true
IsDeathRecapSource = true
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "SpikeDamage", Effect = 1, SpellName = "VorpalSpikes" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "SpikeRatio", Coefficient = 1, SpellName = "VorpalSpikes" } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Attacker", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "SpikeRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "SpikeBonus" } },
  { Function = BBMath, Params = { Src1Var = "SpikeDamage", Src1Value = 0, Src2Var = "SpikeBonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "SpikeDamage" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0, DamageVar = "SpikeDamage",
      DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
      IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
}
