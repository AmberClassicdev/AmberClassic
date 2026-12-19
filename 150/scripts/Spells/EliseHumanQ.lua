-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Neurotoxin: Effect1 (50/95/140/185/230) magic damage plus 8% (+ Coefficient (0.02) % per ability power) of the target's current
-- health; the percentage part is at most Effect2 (60-300) against monsters (neutral units). The 8% is the tooltip's text (the 150
-- record has no field for it). A hit readies a spiderling.
TargetExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Percent" } },
  { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 8, MathOp = MO_ADD, DestVar = "Percent" } },
  { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Percent" } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Target", Function = GetHealth, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "Health", Src1Value = 0, Src2Var = "Percent", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Target", DestVar = "TargetTeam" } },
  { Function = BBIf, Params = { Src1Var = "TargetTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "MonsterCap", Effect = 2 } },
    { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "MonsterCap", Src2Value = 0, MathOp = MO_MIN, DestVar = "Bonus" } },
  } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_Q_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "MaxBrood", Effect = 5, SpellName = "EliseR", LevelVar = "RLevel" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseSpiderlingsReady", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 0, MaxStackVar = "MaxBrood", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
