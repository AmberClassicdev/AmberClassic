-- NOT RETAIL. Bouncing Blade, 1.0.0.150 (kit remade in 1.0.0.145). The globals are the 150 file's (kept by the loader). The blade
-- hits its target for KatarinaQ Effect2 (+ Coefficient x ability power) magic damage, then bounces to the closest enemy within 375 not yet
-- hit, up to 4 bounces (5 units), each bounce dealing 10% less (1.0.0.145 notes: four bounces at 10% less each; 375 is the wiki's bounce
-- range). Each unit hit is marked for 4.25 s (KatarinaQMark; 4 s in the notes, 4.25 in Riot's 151 traffic). The bounce is KatarinaQMis (ExtraSpell3, extra slot 2),
-- fired from the unit just hit, as the 1.0.0.132 Brand Pyroclasm script fires its bounces. The bounce count is CharVars.KatarinaQBounces,
-- reset by each cast.
SelfExecuteBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "KatarinaQBounces", DestVarTable = "CharVars", SrcValue = 0}},
}
-- Each unit hit shows katarina_bouncingBlades_tar bound to it (the 150 file preloads it; RiotZed 4.17 traffic: every victim, bounces
-- included). Riot's 1.0.0.151 traffic (283 casts) also sends the record's own hit effect (the same particle, at head, from the hit pass) on each
-- unit, blade and bounces alike, so both go out (BbHookRouter.RecordHitBesideScript). The mark (KatarinaQMark, 4.25 s) and the 0.25 s
-- KatarinaQMarkSpellShieldCheck are sent as BUFF_Damage and shown, as Riot's server sent them (151: types 12, durations 4.25 and 0.25 on every hit).
-- Sandstorm Katarina (skin 6: DesertKatarina, the seventh skin mesh of Katarina.inibin) gets the _sand variants the 150 file preloads.
TargetExecuteBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BladeDamage", Effect = 2, SpellName = "KatarinaQ", LevelVar = "Level"}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1, SpellName = "KatarinaQ"}},
  {Function = BBSetVarInTable, Params = {DestVar = "Bounces", SrcVar = "KatarinaQBounces", SrcVarTable = "CharVars"}},
  {Function = BBMath, Params = {Src1Var = "Bounces", Src1Value = 0, Src2Value = 0.1, DestVar = "Lost", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src2Var = "Lost", Src1Value = 1, Src2Value = 0, DestVar = "Scale", MathOp = MO_SUBTRACT}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQInternalMark", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQMarkSpellShieldCheck",
    BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25,
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
    DamageVar = "BladeDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 0, PercentOfAttackVar = "Scale",
    SpellDamageRatio = 0, SpellDamageRatioVar = "APRatio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQMark", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 4.25, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "KatarinaSkin"}},
  {Function = BBIf, Params = {Src1Var = "KatarinaSkin", Value2 = 6, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "katarina_bouncingblades_tar_sand.troy", Flags = 0, EffectIDVar = "Impact",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "katarina_bouncingBlades_tar.troy", Flags = 0, EffectIDVar = "Impact",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBMath, Params = {Src1Var = "Bounces", Src1Value = 0, Src2Value = 1, DestVar = "KatarinaQBounces", DestVarTable = "CharVars", MathOp = MO_ADD}},
  {Function = BBIf, Params = {Src1Var = "Bounces", Value2 = 4, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBGetUnitPosition, Params = {UnitVar = "Target", PositionVar = "BouncePos"}},
    {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Target", Range = 375,
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1,
      BuffNameFilter = "KatarinaQInternalMark", InclusiveBuffFilter = false}, SubBlocks = {
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Unit", OverrideCastPosition = true, OverrideCastPosVar = "BouncePos",
        SlotNumber = 2, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true,
        FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false}},
    }},
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "katarinaqinternalmark"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmarkspellshieldcheck"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_bouncingblades_tar_sand.troy"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_bouncingblades_tar.troy"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmark"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmis"}},
}
