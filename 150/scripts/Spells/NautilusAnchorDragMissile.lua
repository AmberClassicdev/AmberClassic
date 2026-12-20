-- Nautilus, Dredge Line: the anchor's flight (see NautilusAnchorDrag.lua). NOT RETAIL: written for Amberline.
-- Buff types as Riot's 1.0.0.151 server sent them (27 hooks): NautilusAnchorDragRoot and NautilusAnchorDragGlobalRoot are BUFF_Net (22, the type of
-- Riot's own roots: DarkBindingMissile and RunePrison too), the global one hidden on the client.
-- The release's stub carries Blitzcrank's leftovers (BuffName LeblancShackleBeam, AutoCooldownByLevel); they are cleared here.
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
BuffName = nil
AutoCooldownByLevel = nil
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "AnchorHit", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "AnchorHit", DestVarTable = "CharVars", SrcValue = 1 } },
    { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "NautilusAnchorDrag", Effect = 1 } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusAnchorDrag", DataField = "Coefficient" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "NautilusFacingFix" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "From" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
    { Function = BBDistanceBetweenPoints, Params = { Point1Var = "From", Point2Var = "TargetPos", DestVar = "Gap" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Attacker", LocationVar = "TargetPos" } },
    { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 0.5, DestVar = "Half", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Half", Src1Value = 0, Src2Value = 37.5, DestVar = "Near", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Near", Src1Value = 0, Src2Value = 0, DestVar = "Near", MathOp = MO_MAX } },
    { Function = BBMath, Params = { Src1Var = "Half", Src1Value = 0, Src2Value = 37.5, DestVar = "Far", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Far", Src1Value = 0, Src2Var = "Gap", Src2Value = 0, DestVar = "Far", MathOp = MO_MIN } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Attacker", Distance = 0, DistanceVar = "Near", OffsetAngle = 0, PositionVar = "Destination", PositionVarTable = "NextBuffVars" } },
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "NautilusAnchorDragGlobalRoot", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Net, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
      { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Attacker", Distance = 0, DistanceVar = "Far", OffsetAngle = 0, PositionVar = "Destination", PositionVarTable = "NextBuffVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "NautilusAnchorDragRoot", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Net, Duration = 0.8, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = false } },
      { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Attacker", Distance = 0, DistanceVar = "Near", OffsetAngle = 0, PositionVar = "Destination", PositionVarTable = "NextBuffVars" } },
    } },
    { Function = BBMath, Params = { Src1Var = "Near", Src1Value = 0, Src2Value = 0.225, DestVar = "PullSpeed", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "PullSpeed", Src1Value = 0, Src2Value = 100, DestVar = "PullSpeed", MathOp = MO_MAX } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "PullSpeed", SrcVar = "PullSpeed" } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Hooked", SrcValue = true } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Victim", SrcVar = "Target" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_DustTrail.troy", BindObjectVar = "Attacker", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Dust", EffectIDVarTable = "NextBuffVars" } },
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "NautilusSkin" } },
    { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_mis_tar_submarine.troy", BindObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Attacker", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_mis_tar_terranian.troy", BindObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Attacker", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_mis_tar_Astro.troy", BindObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Attacker", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_q_mis_tar_base.troy", BindObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", TargetObjectVar = "Attacker", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
    } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_q_impact_enemy_sound.troy", BindObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "NautilusAnchorDrag", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
  } },
}
-- The release's data gives this line a range of 25000 (the anchor's reach is CastRangeDisplayOverride); the line is ended here where
-- NautilusAnchorDrag aimed it (CharVars.AnchorStart, AnchorLength), at the wall or at full reach.
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "AnchorHit", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBDistanceBetweenPoints, Params = { DestVar = "Flown", Point1Var = "MissilePosition", Point2Var = "AnchorStart",
        Point2VarTable = "CharVars" } },
    { Function = BBIf, Params = { Src1Var = "Flown", Src2Var = "AnchorLength", Src2VarTable = "CharVars", CompareOp = CO_GREATER_THAN_OR_EQUAL },
      SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "AnchorHit", DestVarTable = "CharVars", SrcValue = 1 } },
      { Function = BBDestroyMissile, Params = { MissileIDVar = "MissileNetworkID" } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusFacingFix" } },
    { Function = BBIf, Params = { Src1Var = "AnchorWall", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Destination", DestVarTable = "NextBuffVars", SrcVar = "AnchorEnd",
          SrcVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "PullSpeed", SrcValue = 1600 } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Hooked", SrcValue = false } },
      { Function = BBSetVarInTable, Params = { DestVar = "Wall", SrcVar = "AnchorEnd", SrcVarTable = "CharVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_DustTrail.troy", BindObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Dust", EffectIDVarTable = "NextBuffVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_impact_terrain_sound.troy", BindObjectVar = "Nothing", PosVar = "Wall", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "NautilusSkin" } },
      { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_mis_tar_submarine.troy", BindObjectVar = "Nothing", PosVar = "Wall", BoneName = "", TargetObjectVar = "Owner", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_mis_tar_terranian.troy", BindObjectVar = "Nothing", PosVar = "Wall", BoneName = "", TargetObjectVar = "Owner", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_mis_tar_Astro.troy", BindObjectVar = "Nothing", PosVar = "Wall", BoneName = "", TargetObjectVar = "Owner", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_q_mis_tar_base.troy", BindObjectVar = "Nothing", PosVar = "Wall", BoneName = "", TargetObjectVar = "Owner", TargetBoneName = "R_HAND", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Chain", EffectIDVarTable = "NextBuffVars" } },
      } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_q_mis_tar_self.troy", BindObjectVar = "Nothing", PosVar = "Wall", BoneName = "", TargetObjectVar = "Owner", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusAnchorDrag",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
          Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION,
          SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", SpellName = "NautilusAnchorDrag", DataField = "Cooldown",
          DataFieldByLevel = true, LevelVar = "Level" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Refund", SpellName = "NautilusAnchorDrag", Effect = 3, LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "Refund", Src1Value = 0, Src2Value = 0.01, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Value = 1, Src2Var = "Refund", Src2Value = 0, DestVar = "Keep", MathOp = MO_SUBTRACT } },
      { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
      { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
      { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown",
          MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Keep", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown",
          MathOp = MO_MULTIPLY } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 0, SlotType = SpellSlots,
          SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "End", SrcVar = "MissilePosition" } },
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "NautilusSkin" } },
      { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_impact_miss_submarine.troy", BindObjectVar = "Nothing", PosVar = "End", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_impact_miss_terranian.troy", BindObjectVar = "Nothing", PosVar = "End", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Q_impact_miss_Astro.troy", BindObjectVar = "Nothing", PosVar = "End", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "nautilus_q_impact_miss.troy", BindObjectVar = "Nothing", PosVar = "End", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
  } },
  } },
}
