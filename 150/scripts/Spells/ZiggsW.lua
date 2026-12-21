-- Ziggs, Satchel Charge (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The charge is thrown at a point and lies there; it detonates after Effect2 seconds or when Ziggs casts the spell again (ZiggsWToggle,
-- the release's own toggle spell). The blast damages enemies within the spell's CastRadius and knocks them away from the charge; Ziggs is
-- knocked away too when he stands in it, without damage (patch notes, release and V1.0.0.147b). The cooldown starts at the blast.
-- The script follows the shipped Lux Light Singularity (LuxLightstrikeKugel / LuxLightstrikeToggle): one file is both the spell and the
-- self buff named after it (BuffName ZiggsW in the release's stub).
-- Knockbacks as Riot's 150/151 server sent them (WaypointGroupWithSpeed after each ZiggsWToggle, distances from the ZiggsW cast point
-- clamped to 1000; 151 replays 079770ba and 87004ffe, 46 enemy flights and 8 of Ziggs): enemies end 350 units from the charge (or at the
-- first wall) at 600 units/s with gravity 70; Ziggs ends 775 units from it at gravity 30, his speed set so the flight lasts about 0.84 s
-- (463 to 907 units/s). Riot's dash packet starts about one server step (0.05 s) into the flight: every fixed dash of the replays shows its
-- nominal length minus speed x 0.05 (Vayne's Tumble 250 of 300 at 900, Tristana's Rocket Jump 840 of 900 at 1200), so the 8 flights read as
-- 0.79 s of travel plus that step. 0.84 s (7 of the 8; one took 0.87 s) is a choice for the speed rule.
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
  -- A visible combat enchancer on Ziggs: Riot's BuffAdd2 of ZiggsW carries type 2, 4.0 s, not hidden (151 replays, 59 adds).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsW", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Fuse",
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
  -- Ziggs's team sees around the charge while it lies: "Diameter of Sight 400" on the wiki's Ziggs page as of 13 November 2012 (a spectator
  -- replay shows no vision). Reconstruction: for the charge's life, removed at the blast.
  { Function = BBAddPosPerceptionBubble, Params = { TeamVar = "TeamID", Radius = 200, PosVar = "Position", Duration = 25,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSteath = false, BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsWRingGreen.troy",
      EffectNameForOtherTeam = "ZiggsWRingRed.troy", Flags = 0, EffectIDVar = "Ring1", EffectIDVarTable = "InstanceVars",
      EffectID2Var = "Ring2", EffectID2VarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing",
      SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Position", SrcVar = "Position", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Charge", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Ring1", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Ring2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_tar_pool.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_tar.troy", Flags = 0,
        EffectIDVar = "Blast", TargetObjectVar = "Attacker", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "ZiggsW", DataField = "CastRadius" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZiggsW", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZiggsW", DataField = "Coefficient" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Center", DestVarTable = "NextBuffVars", SrcVar = "Position" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Distance", DestVarTable = "NextBuffVars", SrcValue = 350 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IdealDistance", DestVarTable = "NextBuffVars", SrcValue = 350 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 600 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Gravity", DestVarTable = "NextBuffVars", SrcValue = 70 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Position", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    -- Each unit the blast hits shows ZiggsQ_tar: Riot's server sends it with ZiggsW_tar, one per unit that takes MoveAwayCollision (151
    -- spectator replays, 33 of the 46 detonations, the others hit nobody). Pool Party Ziggs gets the client's ZiggsQ_tar_pool, as elsewhere.
    { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsQ_tar_pool.troy", Flags = 0, EffectIDVar = "Hit",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsQ_tar.troy", Flags = 0, EffectIDVar = "Hit",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
    } },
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
    { Function = BBSetVarInTable, Params = { DestVar = "Distance", DestVarTable = "NextBuffVars", SrcValue = 775 } },
    { Function = BBSetVarInTable, Params = { DestVar = "IdealDistance", DestVarTable = "NextBuffVars", SrcValue = 775 } },
    { Function = BBMath, Params = { Src1Value = 775, Src2Var = "OwnDistance", Src2Value = 0, DestVar = "OwnTravel", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "OwnTravel", Src1Value = 0, Src2Value = 0.84, DestVar = "Speed", DestVarTable = "NextBuffVars",
        MathOp = MO_DIVIDE } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", DestVarTable = "NextBuffVars", SrcValue = 30 } },
    -- Riot's BuffAdd2 of ZiggsMoveAwayCollision: type 2 (combat enchancer), 0.5 s, not hidden (151 replays, 9 of 9).
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsMoveAwayCollision",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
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
