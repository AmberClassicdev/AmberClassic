-- NOT RETAIL. The 1.0.0.150 file is empty. Every Katarina hit (Q, W, E, R and basic attacks) first puts this 0.25 s buff on its target;
-- if the target carries Katarina's KatarinaQMark, the mark is removed and deals KatarinaQ Effect3 (+ Coefficient2 x ability power) magic
-- damage (1.0.0.145 notes: the mark detonates on her next attack or spell).
BuffName = "KatarinaQMarkSpellShieldCheck"
OnBuffActivateBuildingBlocks = {
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Attacker", BuffName = "KatarinaQMark"}, SubBlocks = {
    {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "KatarinaQMark"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel}},
    {Function = BBGetSpellEffect, Params = {DestVar = "MarkDamage", Effect = 3, SpellName = "KatarinaQ", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 2, SpellName = "KatarinaQ"}},
    {Function = BBApplyDamage, Params = {AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
      DamageVar = "MarkDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "APRatio",
      PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_enhanced2.troy", Flags = 0, EffectIDVar = "Pop",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmark"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_enhanced2.troy"}},
}
