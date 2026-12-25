-- NOT RETAIL. Shock Blast's orb (1.0.0.150). On the first enemy it touches, or where its path ends, it explodes: every enemy within
-- 175 of the orb takes JayceShockBlast Effect2 (+ Coefficient x bonus attack damage) physical damage (150 tooltip).
-- The 150 missile's flags also admit allies and Jayce himself (AffectFriends without NotAffectSelf): only an enemy stops it here.
-- CharVars.JayceShockBlastDone (cleared by each cast) keeps the end of a flight that already exploded on a unit from exploding again.
-- Through an Acceleration Gate: while Jayce's gate stands (the JayceAccelerationGate buff), each update tests the stretch the orb flew since the
-- last one against the gate's line (the non-retail BBGateCrossing150; 712.5 wide across Jayce's aim, see JayceAccelerationGate.lua). An orb that
-- crosses it ends there without exploding and JayceShockBlastWallMis leaves from the crossing toward CharVars.JayceWallAim. The 150 spell data
-- lists no update interval for this missile (the retail test is not known); MissileUpdateDistanceInterval150 asks the engine for one, short so that
-- a unit just before the gate meets this orb and one just past it the faster orb.
-- At the crossing Jayce gets the hidden JayceShockBlastWallSound for 2 s (type Aura), as Riot's 1.0.0.151 server did (replays of 151 games; Jayce has no
-- change in 151): a 150 buff (this missile's 150 file preloads it) whose own file holds only a VO skin override.
-- The explosion is centred on the orb, not on the enemy it touched, and its effect is drawn there at the orb's height. Riot's replays of 1.0.0.146
-- to 152, 111 enemies near the 225 explosions, 44 hit: circles of 175 to 180 part hit from missed best (6 and 5 exceptions; 275, the CastRadius of
-- JayceShockBlast that this script read before, 25). The farthest one hit stood at 180.
-- The explosion gives Jayce's team sight around it: 160 for 1 s, sent just before the effect. Riot's replays of 1.0.0.146 to 152 (none of 150 has
-- this spell): all 200 explosions, the ones in the air too. JayceShockBlastWallMis has its own. No stealth reveal: the packet does not say.
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
MissileUpdateDistanceInterval150 = 5
TargetExecuteBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM}, SubBlocks = {
    {Function = BBGetMissilePosFromID, Params = {TargetID = 0, TargetIDVar = "MissileNetworkID", ResultVar = "BlastPos"}},
    {Function = BBDestroyMissile, Params = {MissileIDVar = "MissileNetworkID"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSetVarInTable, Params = {DestVar = "JayceShockBlastDone", DestVarTable = "CharVars", SrcValue = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2, SpellName = "JayceShockBlast", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceShockBlast"}},
    {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
    {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
    {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
    {Function = BBAddPosPerceptionBubble, Params = {TeamVar = "TeamID", Radius = 160, PosVar = "BlastPos", Duration = 1,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSteath = false}},
    {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
    {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "BlastPos", EffectName = "jayce_range_q_xp_skn1.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "BlastPos", EffectName = "jayce_range_q_xp.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "BlastPos", Range = 175,
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}
SpellOnMissileEndBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "JayceShockBlastDone", Src1VarTable = "CharVars", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBSetVarInTable, Params = {DestVar = "JayceShockBlastDone", DestVarTable = "CharVars", SrcValue = true}},
    {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2, SpellName = "JayceShockBlast", LevelVar = "Level"}},
    {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "JayceShockBlast"}},
    {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
    {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
    {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
    {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
    {Function = BBAddPosPerceptionBubble, Params = {TeamVar = "TeamID", Radius = 160, PosVar = "MissileEndPosition", Duration = 1,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSteath = false}},
    {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
    {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "MissileEndPosition", EffectName = "jayce_range_q_xp_skn1.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "MissileEndPosition", EffectName = "jayce_range_q_xp.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "MissileEndPosition", Range = 175,
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    }},
  }},
}
SpellOnMissileUpdateBuildingBlocks = {
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "JayceAccelerationGate"}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "JayceShockBlastDone", Src1VarTable = "CharVars", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBGateCrossing150, Params = {FromVar = "JayceOrbPrevious", FromVarTable = "CharVars", ToVar = "MissilePosition",
        GateVar = "JayceGatePos", GateVarTable = "CharVars", GateFacingVar = "JayceGateFrom", GateFacingVarTable = "CharVars", HalfWidth = 356.25,
        CrossedVar = "Crossed", CrossingVar = "Crossing"}},
      {Function = BBIf, Params = {Src1Var = "Crossed", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBSetVarInTable, Params = {DestVar = "JayceShockBlastDone", DestVarTable = "CharVars", SrcValue = true}},
        {Function = BBSetVarInTable, Params = {DestVar = "JayceWallDone", DestVarTable = "CharVars", SrcValue = false}},
        {Function = BBDestroyMissile, Params = {MissileIDVar = "MissileNetworkID"}},
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceShockBlastWallSound", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
        {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel}},
        {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "JayceWallAim", PosVarTable = "CharVars",
          EndPosVar = "JayceWallAim", EndPosVarTable = "CharVars", OverrideCastPosition = true, OverrideCastPosVar = "Crossing", SlotNumber = 1,
          SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true,
          UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
      }},
    }},
  }},
  {Function = BBSetVarInTable, Params = {DestVar = "JayceOrbPrevious", DestVarTable = "CharVars", SrcVar = "MissilePosition"}},
}
