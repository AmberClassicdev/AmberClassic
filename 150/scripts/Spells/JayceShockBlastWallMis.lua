-- NOT RETAIL. Shock Blast through an Acceleration Gate (1.0.0.150). JayceShockBlastMis launches this missile from the point where the orb
-- crossed the gate, toward CharVars.JayceWallAim (1600 from where Jayce fired); speed and range are this spell's own data. It explodes like the
-- orb, on the first enemy it hits or at the end of its path, and deals Effect4 percent more damage at the gate's rank (150 tooltip:
-- "its damage will increase by 40%"; CharVars.JayceGateLevel, set by the gate). The explosion is jayce_range_q_xp_gate.troy, which this
-- spell's 150 file preloads. CharVars.JayceWallDone keeps an end that follows an explosion on a unit from exploding again.
-- Just before the explosion Jayce gets the hidden JayceShockBlastWallSoundHit for 2 s (type Aura), as Riot's 1.0.0.151 server did (replays of 151 games;
-- Jayce has no change in 151): a 150 buff (this spell's 150 file preloads it) whose own file holds only a VO skin override, so its role is
-- the client's sound.
-- The explosion gives Jayce's team sight around it: 250 for 1.25 s, sent just before the effect (Riot's replays of 1.0.0.146 to 152, 447 of 449
-- explosions through a gate; none of 150 has this spell). No stealth reveal: the packet does not say.
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
TargetExecuteBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM}, SubBlocks = {
    {Function = BBDestroyMissile, Params = {MissileIDVar = "MissileNetworkID"}},
    {Function = BBGetUnitPosition, Params = {UnitVar = "Target", PositionVar = "BlastPos"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSetVarInTable, Params = {DestVar = "JayceWallDone", DestVarTable = "CharVars", SrcValue = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "JayceShockBlast"}},
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2, SpellName = "JayceShockBlast", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceShockBlast"}},
    {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
    {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
    {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Boost", Effect = 4, SpellName = "JayceAccelerationGate", LevelVar = "JayceGateLevel",
      LevelVarTable = "CharVars"}},
    {Function = BBMath, Params = {Src1Var = "Boost", Src1Value = 0, Src2Value = 100, DestVar = "Boost", MathOp = MO_DIVIDE}},
    {Function = BBMath, Params = {Src2Var = "Boost", Src1Value = 1, Src2Value = 0, DestVar = "Boost", MathOp = MO_ADD}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "Boost", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceShockBlastWallSoundHit", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
    {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
    {Function = BBAddPosPerceptionBubble, Params = {TeamVar = "TeamID", Radius = 250, PosVar = "BlastPos", Duration = 1.25,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSteath = false}},
    {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
    {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "BlastPos", EffectName = "jayce_range_q_xp_gate_skn1.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "BlastPos", EffectName = "jayce_range_q_xp_gate.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "BlastPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}
SpellOnMissileEndBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "JayceWallDone", Src1VarTable = "CharVars", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSetVarInTable, Params = {DestVar = "JayceWallDone", DestVarTable = "CharVars", SrcValue = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "JayceShockBlast"}},
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2, SpellName = "JayceShockBlast", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceShockBlast"}},
    {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
    {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
    {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Boost", Effect = 4, SpellName = "JayceAccelerationGate", LevelVar = "JayceGateLevel",
      LevelVarTable = "CharVars"}},
    {Function = BBMath, Params = {Src1Var = "Boost", Src1Value = 0, Src2Value = 100, DestVar = "Boost", MathOp = MO_DIVIDE}},
    {Function = BBMath, Params = {Src2Var = "Boost", Src1Value = 1, Src2Value = 0, DestVar = "Boost", MathOp = MO_ADD}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "Boost", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceShockBlastWallSoundHit", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
    {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
    {Function = BBAddPosPerceptionBubble, Params = {TeamVar = "TeamID", Radius = 250, PosVar = "MissileEndPosition", Duration = 1.25,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSteath = false}},
    {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
    {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "MissileEndPosition", EffectName = "jayce_range_q_xp_gate_skn1.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "MissileEndPosition", EffectName = "jayce_range_q_xp_gate.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "MissileEndPosition", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}
