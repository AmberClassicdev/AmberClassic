-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only; the 1.0.0.132 script is older).
-- Counter Strike's strike on every enemy around Jax (CastRadius of the data): JaxCounterStrike's Effect1 (50/75/100/125/150) + 50% bonus
-- attack damage physical damage (the wiki of October 2012: "(+ 50% bonus AD)"; the record's Coefficient, 0.8, is not the figure the
-- tooltip computes), Effect5 (20)% more for each attack Jax dodged, at most Effect4 (100)% more, and a stun of Effect2 (1) s.
SelfExecuteBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell3B", TargetVar = "Attacker", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Counterstrike_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Attacker", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1, SpellName = "JaxCounterStrike", LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Attacker", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "PerDodge", Effect = 5, SpellName = "JaxCounterStrike", LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Most", Effect = 4, SpellName = "JaxCounterStrike", LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "NumCounter", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "PerDodge", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Extra" } },
  { Function = BBIf, Params = { Src1Var = "Extra", Src2Var = "Most", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Extra", SrcVar = "Most" } },
  } },
  { Function = BBMath, Params = { Src1Var = "Extra", Src1Value = 0, Src2Value = 100, MathOp = MO_ADD, DestVar = "Extra" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Extra", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Damage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Stun", Effect = 2, SpellName = "JaxCounterStrike", LevelVar = "Level" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBApplyStun, Params = { AttackerVar = "Attacker", TargetVar = "Target", Duration = 0, DurationVar = "Stun" } },
}
