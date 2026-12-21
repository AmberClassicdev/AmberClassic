-- Lulu, Wild Growth (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- An ally champion (or Lulu) grows for Effect4 seconds: Effect1 + Coefficient * AP more maximum health (given as health too), a model
-- Effect5 % larger. Enemies within CastRadiusSecondary are knocked up when it starts (LuluRBoom) and slowed by Effect2 % while near it
-- (LuluRSlow), a slow that lasts Effect3 seconds past the last touch (1.0.0.150 tooltip "slows nearby enemies by @Effect2Amount@% for
-- @Effect3Amount@ seconds"; LoL Wikia, Lulu, rev 1140810 of 2012-10-08: "for that duration and an additional 1 second").
-- Reconstruction (RiotZed 4.17, MIT): the knock-up lasts 0.5 s.
-- Effects (all preloaded by the 150 file of LuluR; when and where is RiotZed's 4.17 notes, kit.lulu.traffic-417 and kit.lulu.effects-417):
-- with the growth's first update lulu_r_cas.troy on the grown ally, ended with the growth, and lulu_r_forward.troy left to finish;
-- lulu_r_knock_up_impact.troy on each enemy lifted; lulu_r_expire.troy when the growth ends.
-- The LuluR record is an instant cast (SpellData Flags bit 2): the client does not play its AnimationName (Spell4) by itself, so the
-- script plays it at the cast, unlocked and blended (Riot's own 1.0.0.150/151 replays: PlayAnimation of the record's clip in the CastSpellAns's frame; RiotZed 4.17 traffic too).
-- Pix's signal at the cast: Riot's 1.0.0.150/151 server sends one unbound effect in the CastSpellAns's frame, at a point beside Lulu, bone
-- "root", flags 0x20 (150/replays: 27 of 30 casts, on Lulu or on an ally alike): LuluSignalNovaReverse.troy on 11 of them and
-- WaenaSignalNovaReverse.troy on 16 (hash 0x09C2C189; the LuluPassive file of 150 preloads both names, and the 150 client has no particle
-- of the second name, so those 16 showed nothing). Owner rule of 20 December 2026 (an effect Riot failed to show through a wrong name is
-- shown): the existing particle is sent on every cast. What picks one name or the other is not established. The point is Lulu's own
-- position here (Riot's is 200 to 370 from the grown ally in the one game measured, which fits Lulu or Pix; Pix's offset has no source).
SelfExecuteBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Spell4", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "LuluSignalNovaReverse.troy", Flags = 0, EffectIDVar = "PixSignal",
    BoneName = "root", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Health", Effect = 1, LevelVar = "Level" } },
    { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "Power" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", DataField = "Coefficient" } },
    { Function = BBMath, Params = { Src1Var = "Power", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Power", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Health", Src2Var = "Power", Src1Value = 0, Src2Value = 0, DestVar = "Health",
        DestVarTable = "NextBuffVars", MathOp = MO_ADD } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 4, LevelVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluR", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Health", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Scale", SpellName = "LuluR", Effect = 5, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
  { Function = BBMath, Params = { Src1Var = "Scale", Src1Value = 0, Src2Value = 0.01, DestVar = "Scale", DestVarTable = "InstanceVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "LuluR", Effect = 2, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "Slow", DestVarTable = "InstanceVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", DestVarTable = "InstanceVars", SpellName = "LuluR", DataField = "CastRadiusSecondary" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "SlowTime", DestVarTable = "InstanceVars", SpellName = "LuluR", Effect = 3, LevelVar = "Level",
      LevelVarTable = "InstanceVars" } },
  { Function = BBIncHealth, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Health", DeltaVarTable = "InstanceVars", HealerVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Lifted", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatHPPoolMod, TargetVar = "Owner", DeltaVar = "Health", DeltaVarTable = "InstanceVars", Delta = 0 } },
  { Function = BBIncScaleSkinCoef, Params = { OwnerVar = "Owner", Scale = 0, ScaleVar = "Scale", ScaleVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Slow", DestVarTable = "NextBuffVars", SrcVar = "Slow", SrcVarTable = "InstanceVars" } },
    -- Twice a second: Riot's 1.0.0.150/151 servers renewed the slow, and drew its effect, every 0.52 s (338 measured) on a unit that stayed near.
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.5, TrackTimeVar = "LastSlow", TrackTimeVarTable = "InstanceVars",
        ExecuteImmediately = true }, SubBlocks = {
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
          RangeVarTable = "InstanceVars", Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit",
          InclusiveBuffFilter = true }, SubBlocks = {
        -- The first update lifts the enemies around (the growth's start).
        { Function = BBIf, Params = { Src1Var = "Lifted", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
            { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_r_knock_up_impact.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
                SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
                UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Lift" } },
            { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Center" } },
            { Function = BBSetVarInTable, Params = { DestVar = "Center", DestVarTable = "NextBuffVars", SrcVar = "Center" } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "LuluRBoom",
                BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
                BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
          } },
        } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "LuluRSlow", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "SlowTime",
            DurationVarTable = "InstanceVars", BuffVarsTable = "NextBuffVars",
            TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Lifted", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_r_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
        SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Growth", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_r_forward.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
        SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Forward" } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Lifted", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Growth", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_r_expire.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Expire" } },
}
