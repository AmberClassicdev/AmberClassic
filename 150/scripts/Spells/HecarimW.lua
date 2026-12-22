-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Spirit of Dread: Effect2 (80/125/170/215/260) + Coefficient (0.8) ability power magic damage over Effect3 (4) s to the enemies within
-- 525, in eight ticks (the record's CastRadius is 575; in Riot's 1.0.0.151 replays every enemy struck stood within 524 and none of the 20 between
-- 529 and 612 was; the wiki of 5 November 2012 gives 262.5, half of it). Each of them carries HecarimDefileLifeLeech while within reach: Hecarim heals Effect1 (10-30)% of
-- the damage it takes from any source, at most Effect4 (60-180) from minions over the cast. Reconstruction: the tick spacing (0.5 s) and
-- the half-second leech mark are the RiotZed 4.17 kit's. A tick replaces the mark of the one before: in Riot's 150/151 replays the renewal is
-- the replace packet and Hecarim_W_debuff.troy is killed and made again at every tick (863 of 883 lived 0.5 s).
-- Presentation, from the 150 files and RiotZed's 4.17 traffic notes (kit.hecarim.w-traffic, kit.hecarim.w-animation-traffic): the cast
-- plays the upper-body clip Spell2_Upperbody (the 150 blend file has it; the record's own clip, Spell3, is the charge attack's), the cast
-- effect sits on the left hand, the enemy team sees the red aura (hecarim_defile_red.troy, preloaded by the 150 stub), and every second
-- tick each drained unit sends HecarimWVFX (ExtraSpell6, the syphon) to Hecarim.
SelfExecuteBuildingBlocks = {
  -- The whole-body clip while he stands still: see HecarimWAnimation.lua and HecarimRapidSlash.lua.
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "Spell2_Fullbody", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle2", OverrideAnim = "Spell2_Fullbody", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle3", OverrideAnim = "Spell2_Fullbody", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle4", OverrideAnim = "Spell2_Fullbody", OwnerVar = "Owner" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimRapidSlash", ResetDuration = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimWAnimation", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, IsHiddenOnClient = true, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_Upperbody", TargetVar = "Owner", ScaleTime = 0, Lock = false, Blend = true, Loop = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_W_cas.troy", BindObjectVar = "Owner", PosVar = "Owner", BoneName = "L_Hand", TargetBoneName = "L_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Total", Effect = 2 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Total" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Duration", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Value = 0.5, MathOp = MO_DIVIDE, DestVar = "Ticks" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Var = "Ticks", Src2Value = 0, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "TickDamage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "HealPercent", Effect = 1 } },
  { Function = BBMath, Params = { Src1Var = "HealPercent", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "CharVars", DestVar = "HealShare" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "CharVars", DestVar = "MinionCap", Effect = 4 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "MinionHealed", SrcValue = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimW", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", DurationVarTable = "NextBuffVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TickDamage", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Tick", SrcValue = 0 } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Defile.troy", EffectNameForOtherTeam = "hecarim_defile_red.troy", FOWTeamOverrideVar = "TeamID", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "LastTick", ExecuteImmediately = true, TimeBetweenExecutions = 0.5 }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Tick", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "Tick" } },
    { Function = BBMath, Params = { Src1Var = "Tick", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 2, MathOp = MO_MODULO, DestVar = "Odd" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Level" } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 525, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "HecarimDefileLifeLeech", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "HecarimDefileLifeLeechMinion", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, Duration = 0.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
      { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "TickDamage", DamageVarTable = "InstanceVars", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PERIODIC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBIf, Params = { Src1Var = "Odd", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "From" } },
          { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", OverrideCastPosVar = "From", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 5, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        } },
      } },
    } },
  } },
}
