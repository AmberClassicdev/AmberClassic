-- NOT RETAIL. Shunpo, 1.0.0.150 (kit remade in 1.0.0.145). Globals are the 150 file's. The blink is the 1.0.0.132 Shunpo (ShadowStep)
-- script: Katarina teleports past the target unit, friend or foe: 250 beyond the gap between the two bodies, 200 less when that point is not
-- pathable. Riot's 1.0.0.150/151 replays (439 Shunpos on enemies): she lands 120 past the centre of a champion of radius 65, 105 of one of
-- radius 80, 137 past a minion (48), or 80 short of it at a wall. An enemy takes KatarinaE Effect1 (+ Coefficient x ability power)
-- magic damage. She then takes Effect2 percent less damage for 3 s (KatarinaEReduction): "reduced damage for 3 seconds" (150 tooltip,
-- fontconfig_en_US 0.0.0.112; the 1.0.0.145 notes say the same, 20% fixed to the intended 15% in 1.0.0.146; 1.5 s only from V3.01).
-- Sandstorm Katarina (skin 6: DesertKatarina, the seventh skin mesh of Katarina.inibin) gets the _sand variants the 150 file preloads.
-- Riot's 1.0.0.150/151 replays: PlayAnimation "spell3" in the frame of every Shunpo cast (530 of 530), with the no-blend bit 0x80 (543 of 543).
SelfExecuteBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "spell3", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false}},
}
TargetExecuteBuildingBlocks = {
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "Target"}},
  {Function = BBDistanceBetweenObjects, Params = {DestVar = "Distance", ObjectVar1 = "Owner", ObjectVar2 = "Target"}},
  {Function = BBMath, Params = {Src1Var = "Distance", Src1Value = 0, Src2Value = 250, DestVar = "FinalDistance", MathOp = MO_ADD}},
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "FinalDistance", OffsetAngle = 0,
    PositionVar = "TargetPos"}},
  {Function = BBIsPathable, Params = {DestPosVar = "TargetPos", ResultVar = "Pathable"}},
  {Function = BBIf, Params = {Src1Var = "Pathable", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBMath, Params = {Src1Var = "FinalDistance", Src1Value = 0, Src2Value = 200, DestVar = "FinalDistance", MathOp = MO_SUBTRACT}},
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "FinalDistance", OffsetAngle = 0,
      PositionVar = "TargetPos"}},
  }},
  -- Riot: the three effects name the landing point as their target point (604 of 604) and stand where she left.
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_shadowStep_cas.troy", Flags = 0, EffectIDVar = "Smoke",
    TargetObjectVar = "Owner", TargetPosVar = "TargetPos", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "CastPos"}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "KatarinaSkin"}},
  {Function = BBIf, Params = {Src1Var = "KatarinaSkin", Value2 = 6, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "CastPos", EffectName = "katarina_shadowstep_sand_return.troy", Flags = 0,
      EffectIDVar = "Return", TargetObjectVar = "Owner", TargetPosVar = "TargetPos", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "CastPos", EffectName = "katarina_shadowStep_return.troy", Flags = 0,
      EffectIDVar = "Return", TargetObjectVar = "Owner", TargetPosVar = "TargetPos", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBTeleportToPosition, Params = {OwnerVar = "Owner", CastPositionName = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Percent", Effect = 2}},
  {Function = BBMath, Params = {Src1Var = "Percent", Src1Value = 0, Src2Value = 100, DestVar = "Reduction", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KatarinaEReduction", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBIf, Params = {Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM}, SubBlocks = {
    -- Hidden on the client, as in Riot's 150/151 traffic: the adds that follow this spell are type 12, hidden (those of the Q are shown).
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KatarinaQMarkSpellShieldCheck",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Damage", Effect = 1}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio", Coefficient = 1}},
    {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "APRatio",
      PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", PosVar = "Target", EffectName = "katarina_shadowStep_tar.troy", Flags = 0,
      EffectIDVar = "Hit", TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
      {Function = BBIssueOrder, Params = {WhomToOrderVar = "Owner", TargetOfOrderVar = "Target", Order = AI_ATTACKTO}},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBIfHasBuff, Params = {OwnerVar = "Target", AttackerVar = "Nothing", BuffName = "SharedWardBuff"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "Destealth", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadParticle, Params = {Name = "katarina_shadowstep_cas.troy"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_shadowstep_sand_return.troy"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_shadowstep_return.troy"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaereduction"}},
  {Function = BBPreloadSpell, Params = {Name = "destealth"}},
  {Function = BBPreloadSpell, Params = {Name = "katarinaqmarkspellshieldcheck"}},
  {Function = BBPreloadParticle, Params = {Name = "katarina_shadowstep_tar.troy"}},
}
