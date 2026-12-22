-- Zyra, Rampant Growth (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Zyra plants a seed (a ZyraSeed unit nothing can target) at the point; it lasts 32 seconds (Riot: the buff
-- of 325 seeds and the seeds nobody used; the wiki of the time says 30). Seeds come from two
-- charges, one regained every Effect1 seconds (cooldown reduction applies; the ammunition buff ZyraSeedCharge on Zyra keeps the count). An enemy champion that
-- steps on a seed destroys it and is marked for 2 s (ZyraSeedTrapVision). Passive: Effect2 % cooldown reduction (ZyraSeedCharge).
-- Deadly Bloom turns a seed into a Thorn Spitter, Grasping Roots into a Vine Lasher. The spell is also the seed's own buff.
-- Reconstruction (release notes and RiotZed 4.17, MIT): the 100-unit step and 0.25 s before a seed can be
-- stepped on. Effect3 and Effect4 are not used: no source of the time says what they are. The tooltip's limit of 4 seeds planted at
-- once is kept by removing the oldest when a fifth is planted (Reconstruction: no source says which seed gives way).
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
BuffName = nil
BuffTextureName = nil
ChainMissileParameters = nil
-- No charge left (ZyraSeedCharge at one stack): the client and the server refuse the cast.
CanCastBuildingBlocks = {
  { Function = BBGetStatus, Params = { TargetVar = "Owner", DestVar = "CanCast", Status = GetCanCast } },
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "ZyraSeedCharge", DestVar = "Count" } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = false } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "CanCast", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = true } },
  } },
}
SelfExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0,
        PositionVar = "TargetPos" } },
  } },
  -- Both hand effects of the cast, on her left hand (1.0.0.150/151 replays: 61 of 61 casts send the pair, L_HAND as both bones).
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Zyra_W_cas.troy", BoneName = "L_HAND", TargetBoneName = "L_HAND", Flags = 0, EffectIDVar = "CastFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Zyra_W_cas_02.troy", BoneName = "L_HAND", TargetBoneName = "L_HAND", Flags = 0, EffectIDVar = "CastFx2",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  -- At most 4 seeds planted (1.0.0.150 tooltip): a fifth replaces the one with the least time left, the oldest.
  { Function = BBSetVarInTable, Params = { DestVar = "Planted", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "LeastLeft", SrcValue = 1000 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 30000,
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Planted1", BuffNameFilter = "ZyraSeed", InclusiveBuffFilter = true },
      SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Planted", Src1Value = 0, Src2Value = 1, DestVar = "Planted", MathOp = MO_ADD } },
    { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Planted1", BuffName = "ZyraSeed", DestVar = "Left" } },
    { Function = BBIf, Params = { Src1Var = "Left", Src2Var = "LeastLeft", CompareOp = CO_LESS_THAN }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "LeastLeft", SrcVar = "Left" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Oldest", SrcVar = "Planted1" } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Planted", Value2 = 4, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Oldest", AttackerVar = "Owner", BuffName = "ZyraSeed" } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "Seed", Skin = "ZyraSeed", AiScript = "idle.lua", PosVar = "TargetPos", Team = TEAM_NEUTRAL,
      TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true, IgnoreCollision = true,
      Placemarker = false, VisibilitySize = 0, DestVar = "Seed", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Seed", AttackerVar = "Owner", BuffName = "ZyraSeed", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 32, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  -- A charge is spent. From two charges the recharge starts now; from one it goes on (Riot: dur 15.64 at the first, 15.09 left at the second).
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "ZyraSeedCharge", DestVar = "Count" } },
  { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Recharge", SpellName = "ZyraSeed", Effect = 1, LevelVar = "WLevel" } },
    { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
    { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Recharge", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Recharge", MathOp = MO_MULTIPLY } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraSeedCharge", ResetDuration = 0,
        ResetDurationVar = "Recharge" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraSeedCharge", ResetDuration = 0 } },
  } },
}
-- The seed itself.
-- Effects: the names the 1.0.0.150 stub of this script preloads (base skin).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  -- The seed's own glow (Riot: 325 seeds of 325; PosVar gives it the direction toward the map's origin Riot sends), and the team rings under it. Riot's rings never showed: the server named them with a space
  -- too many. They are shown here, like the other effects lost to a spelling mistake (project owner's choice).
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "Zyra_Seed_Indicator_hellvine.troy", Flags = 0, EffectIDVar = "Seed", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "Zyra_seed_indicator.troy", Flags = 0, EffectIDVar = "Seed", EffectIDVarTable = "InstanceVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", PosVar = "Owner", EffectName = "Zyra_seed_indicator_team_green.troy", EffectNameForOtherTeam = "Zyra_seed_indicator_team_red.troy",
      Flags = 0, EffectIDVar = "Ring", EffectIDVarTable = "InstanceVars", EffectID2Var = "Ring2", EffectID2VarTable = "InstanceVars",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "ZyraSeed", DestVar = "Left" } },
  { Function = BBIf, Params = { Src1Var = "Left", Value2 = 31.75, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Owner", Range = 100,
        Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Hero", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Hero", AttackerVar = "Attacker", BuffName = "ZyraSeedTrapVision",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1,
          Duration = 2, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZyraSkin" } },
      { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "Zyra_w_seedTrap_trigger_hellvine.troy", Flags = 0, EffectIDVar = "TrapFx",
            TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", EffectName = "Zyra_w_seedTrap_trigger.troy", Flags = 0, EffectIDVar = "TrapFx",
            TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      } },
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetTargetable } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Seed", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Ring", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Ring2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "zyra_seed_death_sound.troy", Flags = 0, EffectIDVar = "DeathFx",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", TargetVar = "Owner", Damage = 9999, DamageType = TRUE_DAMAGE,
      SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 1 } },
}
