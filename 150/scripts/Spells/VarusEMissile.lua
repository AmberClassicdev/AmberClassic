-- Varus, Hail of Arrows: the volley, and the corrupted ground it leaves (see VarusE.lua). NOT RETAIL: written for Amberline
-- (150/scripts/README.md). When the volley reaches its marker, the marker carries the ground for Effect3 seconds as this script's own
-- buff (the 1.0.0.150 stub is a spell and a buff, and names every effect used here: VarusEAOE at the landing, VarusEHit_Sound and
-- globalhit_orange_tar on each unit the volley hits (where Riot's 4.14-4.16 servers put them, RiotZed kit.varus.traffic-416),
-- VarusECircleGreen for his team and VarusECircleRed for the other while the ground lasts; the buffs Slow, Internal_50MS and
-- GrievousWound on the enemies standing in it). The landing deals the damage and detonates Blight (VarusWDetonate); it and every pass
-- (0.25 s) slows and cuts the healing of the enemies inside for 1 s: Riot's 1.0.0.151 server added Slow for 1 s (205 of 205 on heroes and
-- minions at a volley), GrievousWound for 1 s on heroes (81) and VarusGrieviousWoundsMinion for 1 s on everything else (146).
BuffName = nil
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", SpellName = "VarusE", Effect = 3, LevelVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "VarusEMissile", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration", BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
}
-- One pass over the ground: the slow and the healing cut on every enemy inside.
local Pass = {
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Varus", SrcVar = "Attacker" } },
  -- 300, not the record's CastRadius (235, the aiming circle). Riot's 1.0.0.151 replays: 169 units hit, spread evenly up to 297 from the
  -- landing, minions and champions alike; no patch note names this radius. The slow has the same reach: it
  -- was on 30 of the 31 units hit beyond 240 at the landing.
  { Function = BBSetVarInTable, Params = { DestVar = "Reach", SrcValue = 300 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "VarusE", Effect = 2, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  { Function = BBSetVarInTable, Params = { DestVar = "AttackSpeedMod", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Varus", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Varus", BuffName = "Slow", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
    -- The unit's own, as in the 132 scripts: GrievousWound does nothing without it. Riot's halved the regeneration (151, 72 of 72).
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Unit", BuffName = "Internal_50MS", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Varus", BuffName = "GrievousWound", BuffAddType = BUFF_RENEW_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Varus", BuffName = "VarusGrieviousWoundsMinion", BuffAddType = BUFF_RENEW_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "VarusEAOE.troy", Flags = 0, EffectIDVar = "Arrows",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "VarusECircleGreen.troy", BoneName = "top", EffectNameForOtherTeam = "VarusECircleRed.troy",
      Flags = 0, EffectIDVar = "Circle", EffectIDVarTable = "InstanceVars", EffectID2Var = "Circle2", EffectID2VarTable = "InstanceVars",
      TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  -- The volley strikes as it lands. Riot's servers sent the damage, Slow and the healing cut with VarusEAOE (0.745 s after the cast answer: 284 volleys
  -- with a hit, 1.0.0.146 and 147 before this patch, 151 and 152 after it). The update pass below comes up to 0.25 s later.
  { Function = BBIf, Params = { Src1Var = "Level", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_NOT_EQUAL }, SubBlocks = Pass },
  { Function = BBGetSpellEffect, Params = { DestVar = "BaseDamage", SpellName = "VarusE", Effect = 1, LevelVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Ratio", SrcValue = 0.6 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Varus", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, DestVar = "ADPart", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "BaseDamage", Src1Value = 0, Src2Var = "ADPart", Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Varus", CenterVar = "Owner", Range = 0, RangeVar = "Reach",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Target", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Attacker", SrcVar = "Varus" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Varus", DestVar = "TeamID" } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "VarusEHit_Sound.troy", Flags = 0, EffectIDVar = "SoundFx",
        TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "globalhit_orange_tar.troy", Flags = 0, EffectIDVar = "HitFx",
        TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Varus", CallForHelpAttackerVar = "Varus", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "VarusWDetonate", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
-- Riot's server took the arrows and the circle away together, 4.1 s after the landing (306 volleys in the 1.0.0.151 and 152 replays).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Arrows", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Circle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Circle2", EffectIDVarTable = "InstanceVars" } },
}
-- Its later passes, every 0.25 s: the slow and the healing cut again, on whoever stands inside.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "LastPass", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = true }, SubBlocks = Pass },
}
