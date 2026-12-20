-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). Ryze, Spell Flux.
-- In 1.0.0.132 Spell Flux was a chain missile (CastType 2, ChainMissileParameters, MaximumHits 5). In 1.0.0.150 the record is a plain homing
-- missile (CastType 1) and each bounce is its own missile, SpellFluxMissile (ExtraSpell2 of Ryze's character file, preloaded by this
-- script's 150 stub). Riot's 1.0.0.151 traffic (73 replays, Ryze unchanged from 150 to 151; 162 Spell Flux casts, 653 SpellFluxMissile):
-- each bounce leaves the unit hit at the moment of the hit, at speed 1000; five hops in all, Ryze's included (85 casts hit five enemies,
-- ABABA, ABCBC, ABCDE...; with Ryze in the chain ARARA, ABABR...), the enemy hops within 400 of the unit left (398 at most, the 1.0.0.139
-- note "Bounce radius increased to 400 from 375"; the 150 record still says 375); a bounce goes to Ryze when no other enemy is near (161
-- of them, up to 710 from the unit left in all but 3). The unit just left is the only one excluded: the chain goes back and forth
-- (ABABA 18 casts, ABCBC 10), where the 132 chain planner preferred a unit not hit yet.
-- Choices without a source: the closest enemy unit is picked (the traffic has no unit positions to check it against), and Riot's
-- several missiles at once after a hop to Ryze (up to 7 in one frame, 25 casts of 162) are not reproduced: one missile per hop.
-- SpellFlux starts the count of hops (CharVars.FluxHits) at its own hit; SpellFluxMissile.lua runs the same hit.
-- No chain: the 1.0.0.132 file's ChainMissileParameters stay out of this script.
ChainMissileParameters = nil
BuffName = "Spell Flux"
BuffTextureName = "Ryze_LightningFlux.dds"
AutoCooldownByLevel = { 150, 120, 90 }
DoesntTriggerSpellCasts = false
DoesntBreakShields = false
NotSingleTargetSpell = false
IsDamagingSpell = true
CastingBreaksStealth = true
SpellDamageRatio = 1
TargetExecuteBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "FluxHits", DestVarTable = "CharVars", SrcValue = 0 } },
  -- The hit (the 1.0.0.132 SpellFlux TargetExecute with Spell Flux's 1.0.0.150 numbers: Effect1 50-130 magic damage, Coefficient 0.35,
  -- Effect2 12-24 magic resist for 5 s, Effect3 1% of Ryze's maximum mana added to the damage, 1.0.0.139: "Has a 1% Mana ratio").
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Attacker", SlotType = SpellSlots, SpellSlotValue = 2,
      DestVar = "Level", SpellbookType = SPELLBOOK_CHAMPION } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Shred", SpellName = "SpellFlux", Effect = 2, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Shred", Src1Value = 0, Src2Value = -1, MathOp = MO_MULTIPLY, DestVar = "ResistanceMod", DestVarTable = "NextBuffVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SpellFlux", Effect = 1, LevelVar = "Level" } },
  -- Effect3 is 1 at every rank (the record stores it as a boolean, which BBGetSpellEffect does not read as a number): 1% of the maximum mana.
  { Function = BBGetPAROrHealth, Params = { DestVar = "PAR", OwnerVar = "Attacker", Function = GetMaxPAR, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "PAR", Src1Value = 0, Src2Value = 0.01, DestVar = "ManaDamage", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "ManaDamage", Src1Value = 0, Src2Var = "Damage", Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 0.5, DestVar = "UltDamage", MathOp = MO_MULTIPLY } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "SpellFlux_tar2.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, PersistsThroughReconnect = false,
      BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SpellFlux", BuffAddType = BUFF_RENEW_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Shred, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0.35,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "DesperatePower" }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "DesperatePower_aoe.troy", Flags = 0, EffectIDVar = "Splash",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, PersistsThroughReconnect = false,
          BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Target", Range = 300,
          Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ManaLeach_tar.troy", Flags = 0, EffectIDVar = "Leach",
              TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, PersistsThroughReconnect = false,
              BindFlexToOwnerPAR = false, FollowsGroundTilt = false, FacesTarget = false } },
          { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
              DamageVar = "UltDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1,
              SpellDamageRatio = 0.175, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        } },
      } },
    } },
  } },
  { Function = BBMath, Params = { Src1Var = "FluxHits", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "FluxHits",
      DestVarTable = "CharVars", MathOp = MO_ADD } },
  -- The bounce: SpellFluxMissile (ExtraSpell2 of Ryze's 1.0.0.150 character file) from the unit hit to the closest other enemy unit within 400,
  -- Ryze when there is none (his hop hits nothing), five hops in all.
  { Function = BBIf, Params = { Src1Var = "FluxHits", Src1VarTable = "CharVars", Value2 = 5, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Fired", SrcValue = false } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "From" } },
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Target", Range = 400,
        Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 2 }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Target", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Fired", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "To" } },
          { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Unit", PosVar = "To", EndPosVar = "To",
              OverrideCastPosition = true, OverrideCastPosVar = "From", SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0,
              OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
              ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
          { Function = BBSetVarInTable, Params = { DestVar = "Fired", SrcValue = true } },
        } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Fired", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", Src2Var = "Owner", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Target", DestVar = "Gap" } },
          { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 710, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "To" } },
            { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Owner", PosVar = "To", EndPosVar = "To",
                OverrideCastPosition = true, OverrideCastPosVar = "From", SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0,
                OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false,
                ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
          } },
        } },
      } },
    } },
  } },
}
-- The SpellFlux buff: the magic resist reduction (InstanceVars.ResistanceMod, negative) for its 5 s.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "ResistanceMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", Delta = 0, DeltaVar = "ResistanceMod", DeltaVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", Delta = 0, DeltaVar = "ResistanceMod", DeltaVarTable = "InstanceVars" } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadParticle, Params = { Name = "spellflux_tar2.troy" } },
  { Function = BBPreloadSpell, Params = { Name = "spellfluxmissile" } },
  { Function = BBPreloadParticle, Params = { Name = "desperatepower_aoe.troy" } },
  { Function = BBPreloadParticle, Params = { Name = "manaleach_tar.troy" } },
}
