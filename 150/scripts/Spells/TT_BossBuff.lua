-- NOT RETAIL. Crest of Crushing Wrath as Vilemaw gives it (1.0.0.150, the new Twisted Treeline; BuffName TTBossBuff, the stub's). The
-- living champions of the team that kills Vilemaw get it for 120 seconds (TT_SpiderbossApplicator). Tooltip game_buff_tooltip_TTBossBuff:
-- "This unit's health and mana are regenerating, and this champion has increased attack speed and cooldown reduction". Sources:
-- LoL wiki, page Crest of Crushing Wrath (revision of 4 November 2012): duration 2:00, "bonus health and mana regeneration as well as
-- increased attack speed and cooldown reduction", lost on death; page Vilemaw (revisions of 27 October to 6 December 2012): "an attack
-- speed buff and 20% cooldown reduction".
-- Reconstruction (no 2012 source gives the amounts): the attack speed is +20%, the figure of Crest of Nature's Fury, the old Twisted
-- Treeline's attack speed and cooldown buff this crest replaced in 1.0.0.150 (V1.0.0.52: "increase attack speed by 20% and reduce
-- cooldowns by 10%"); the regeneration is 1% of maximum health and of maximum mana each second, the share Crest of the Ancient Golem's
-- 1.0.0.132 script (Spells/CrestoftheAncientGolem.luaobj) gives of the maximum mana.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentCooldownMod, TargetVar = "Owner", Delta = -0.2 } },
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0.2 } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.01, DestVar = "HealthRegen", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncFlatHPRegenMod, TargetVar = "Owner", DeltaVar = "HealthRegen", Delta = 0 } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "MaxMana", OwnerVar = "Owner", Function = GetMaxPAR, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "MaxMana", Src1Value = 0, Src2Value = 0.01, DestVar = "ManaRegen", MathOp = MO_MULTIPLY } },
  { Function = BBIncFlatPARRegenMod, Params = { PARType = PAR_MANA, TargetVar = "Owner", DeltaVar = "ManaRegen", Delta = 0 } },
}
