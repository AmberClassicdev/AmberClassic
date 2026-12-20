-- Ziggs, Satchel Charge (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The charge is thrown at a point and lies there; it detonates after Effect2 seconds or when Ziggs casts the spell again (ZiggsWToggle,
-- the release's own toggle spell). The blast damages enemies within the spell's CastRadius and knocks them away from the charge; Ziggs is
-- knocked away too when he stands in it, without damage (patch notes, release and V1.0.0.147b). The cooldown starts at the blast.
-- The script follows the shipped Lux Light Singularity (LuxLightstrikeKugel / LuxLightstrikeToggle): one file is both the spell and the
-- self buff named after it (BuffName ZiggsW in the release's stub).
-- Knockback distances and speeds are a Reconstruction: 400 units away from the charge, as RiotZed chose for 4.17 (MIT,
-- content/kits/authored/ziggs.lua, kit.ziggs.authored-policy); enemies at 600 units/s with gravity 50, Ziggs at 720 with gravity 30
-- (Riot's server in RiotZed's captures: enemies 600 / 50, Ziggs 560 to 850 / 30).
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it.
SelfExecuteBuildingBlocks = {
  { Function = BBSealSpellSlot, Params = { SpellSlot = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, TargetVar = "Owner",
      State = true } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
      OwnerVar = "Owner", BroadcastEvent = false } },
}
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "WCooldown", DestVarTable = "NextBuffVars", SpellName = "ZiggsW", DataField = "Cooldown",
      DataFieldByLevel = true, LevelVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Position", DestVarTable = "NextBuffVars", SrcVar = "MissileEndPosition" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Fuse", SpellName = "ZiggsW", Effect = 2, LevelVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsW", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Fuse",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Position", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "WCooldown", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "ZiggsWToggle",
      TargetVar = "Owner" } },
  { Function = BBSealSpellSlot, Params = { SpellSlot = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, TargetVar = "Owner",
      State = false } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Position", SrcVar = "Position", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ZiggsWPosition", DestVarTable = "CharVars", SrcVar = "Position", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_mis_ground_pool.troy", Flags = 0,
        EffectIDVar = "Charge", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_mis_ground.troy", Flags = 0,
        EffectIDVar = "Charge", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsWRingGreen.troy",
      EffectNameForOtherTeam = "ZiggsWRingRed.troy", Flags = 0, EffectIDVar = "Ring1", EffectIDVarTable = "InstanceVars",
      EffectID2Var = "Ring2", EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
      SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Position", SrcVar = "Position", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Charge", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Ring1", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Ring2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_tar_pool.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_tar.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "ZiggsW", DataField = "CastRadius" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZiggsW", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZiggsW", DataField = "Coefficient" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", DestVarTable = "NextBuffVars", SrcVar = "Position" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Distance", DestVarTable = "NextBuffVars", SrcValue = 400 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IdealDistance", DestVarTable = "NextBuffVars", SrcValue = 400 } },
  -- Riot's server threw the enemies at 600 units/s on an arc of gravity 50 (RiotZed kit.ziggs.w-self-knock-traffic, 4.14-4.16 captures).
  { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 600 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Gravity", DestVarTable = "NextBuffVars", SrcValue = 50 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Position", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "MoveAwayCollision",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1,
          Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "OwnDistance", Point1Var = "OwnerPos", Point2Var = "Position" } },
  { Function = BBIf, Params = { Src1Var = "OwnDistance", Src2Var = "Radius", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 720 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", DestVarTable = "NextBuffVars", SrcValue = 30 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsMoveAwayCollision",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
        Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "ZiggsW",
      TargetVar = "Owner" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Multiplier", Src2Var = "WCooldown", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "NewCooldown", MathOp = MO_MULTIPLY } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "NewCooldown", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
}
