-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Devastating Charge's attack (ExtraSpell2, armed by HecarimRampSpeed). Riot's 1.0.0.151 traffic (150/replays/151, 122 hits):
-- - one damage packet per hit, the charge's damage only (39 on a Garen at 4 min, 121 on a monster), no basic attack's damage beside it:
--   Effect4 (40-180) to Effect3 (80-360) by the distance run (full at 1000), plus 0.5 to 1.0 bonus attack damage;
-- - on a unit: hecarim_e_tar, HecarimRampStunCheck (hidden Stun, 0.01 s) and a Stun of 0.01 s; the knockback goes with StunCheck
--   (HecarimRampStunCheck), which is how Riot's traffic splits it: no StunCheck and no knockback on Dragon (ResistantSkinDragon refuses
--   BUFF_Stun), on Olaf in Ragnarok, on wards, or on a unit the hit killed;
-- - on a turret: a plain attack's damage, no stun, no knockback (Turret_T1_C_05_A);
-- - HecarimRampSpeed is removed in the hit's frame. A swing started before the buff ran out still lands as the charge's hit, after it
--   (462aa71d, 317.8 s: buff gone at 4.07 s, hit at 4.12 s with StunCheck and a 273 knockback), so all of it is here and not in the buff.
-- Reconstruction (no source): a structure that is not an AI (inhibitor, nexus) takes the plain attack, as a turret does.
TargetExecuteBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Charge", SrcValue = false } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Charge", SrcValue = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Charge", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "Here" } },
    { Function = BBDistanceBetweenPoints, Params = { Point1Var = "Here", Point2VarTable = "CharVars", Point2Var = "HecarimRampPrevious", DestVar = "Step" } },
    { Function = BBMath, Params = { Src1Var = "HecarimRampTravelled", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Step", Src2Value = 0, MathOp = MO_ADD, DestVar = "Fraction" } },
    { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 1000, MathOp = MO_DIVIDE, DestVar = "Fraction" } },
    { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 1, MathOp = MO_MIN, DestVar = "Fraction" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Attacker", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Low", Effect = 4, SpellName = "HecarimRamp", LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "High", Effect = 3, SpellName = "HecarimRamp", LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "High", Src1Value = 0, Src2Var = "Low", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Span" } },
    { Function = BBMath, Params = { Src1Var = "Span", Src1Value = 0, Src2Var = "Fraction", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Span" } },
    { Function = BBMath, Params = { Src1Var = "Low", Src1Value = 0, Src2Var = "Span", Src2Value = 0, MathOp = MO_ADD, DestVar = "Hit" } },
    { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
    { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "Ratio" } },
    { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Attacker", DestVar = "BonusAD" } },
    { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "RatioDamage" } },
    { Function = BBMath, Params = { Src1Var = "Hit", Src1Value = 0, Src2Var = "RatioDamage", Src2Value = 0, MathOp = MO_ADD, DestVar = "Hit" } },
    -- The charge's damage does not crit.
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Critical, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "HitResult", SrcValue = HIT_Normal } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Attacker", DestVar = "Hit" } },
  } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0, DamageVar = "Hit", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBIf, Params = { Src1Var = "Charge", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_E_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Attacker" } },
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "HecarimRampStunCheck", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Stun, Duration = 0.01, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
        { Function = BBApplyStun, Params = { AttackerVar = "Attacker", TargetVar = "Target", Duration = 0.01 } },
      } },
    } },
  } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "HecarimRampSpeed" } },
}
