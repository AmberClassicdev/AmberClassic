-- NOT RETAIL. Void Spike's spike, 1.0.0.150 (ExtraSpell1). On the first enemy it hits the spike stops and explodes (khazix_w_detonate.troy,
-- the effect the 150 file preloads): every enemy within KhazixWMissile's cast radius of that unit takes KhazixW Effect1 (+ KhazixW
-- Coefficient x bonus attack damage) physical damage, and Kha'Zix heals for KhazixW Effect2 (+ KhazixW Coefficient2 x ability power) if he
-- stands within that radius (150 tooltip). The radius is the spike's own cast radius, as in the RiotZed public source; no 1.0.0.150 source
-- gives it. With Spike Racks a unit already struck by this cast (KhazixWExplosionCheck, 1 s) is skipped and Kha'Zix heals once
-- (KhazixWSelfHealing, cleared by each cast). The side spikes are KhazixWMissileSides.lua, the ones that carry Unseen Threat
-- KhazixWMissileSidesEnhanced.lua.
TargetExecuteBuildingBlocks = {
  {Function = BBDestroyMissile, Params = {MissileIDVar = "MissileNetworkID"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "KhazixWMissile"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1, SpellName = "KhazixW", LevelVar = "Level"}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "KhazixW"}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Target", PositionVar = "BlastPos"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "BlastPos", EffectName = "khazix_w_detonate.troy", Flags = 0,
    EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "BlastPos", Range = 0, RangeVar = "Radius",
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Unit", CasterVar = "Owner", BuffName = "KhazixWExplosionCheck"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "KhazixWExplosionCheck", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Distance", ObjectVar = "Owner", PointVar = "BlastPos"}},
  {Function = BBIf, Params = {Src1Var = "Distance", Src2Var = "Radius", CompareOp = CO_LESS_THAN_OR_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixWSelfHealing"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixWSelfHealing", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
      {Function = BBGetSpellEffect, Params = {DestVar = "Heal", Effect = 2, SpellName = "KhazixW", LevelVar = "Level"}},
      {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 2, SpellName = "KhazixW"}},
      {Function = BBGetStat, Params = {Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower"}},
      {Function = BBMath, Params = {Src1Var = "AbilityPower", Src2Var = "APRatio", Src1Value = 0, Src2Value = 0, DestVar = "APHeal", MathOp = MO_MULTIPLY}},
      {Function = BBMath, Params = {Src1Var = "APHeal", Src2Var = "Heal", Src1Value = 0, Src2Value = 0, DestVar = "Heal", MathOp = MO_ADD}},
      {Function = BBIncHealth, Params = {TargetVar = "Owner", Delta = 0, DeltaVar = "Heal", HealerVar = "Owner"}},
    }},
  }},
}
