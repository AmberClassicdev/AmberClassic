-- Lulu, Pix: the buff on Pix that makes it follow (see CharScriptLulu.lua). NOT RETAIL: written for Amberline.
-- Its caster is Lulu, so CharVars are hers: PixTarget (the unit Pix is with), PixAway (1 while Help, Pix! holds it elsewhere) and PixUntil.
-- Pix carries lulu_faerie_idle_passive_team_id_ally.troy on its bone "root", and the _enemy one for the other team (the pair and the bone
-- the 150 file of LuluRobotBuddyPassive preloads). When Help, Pix! ends, Pix blinks back to Lulu with lulu_faerie_blink.troy at both ends
-- (RiotZed's 4.17 notes, kit.lulu.traffic-417 and kit.lulu.pix-follow-traffic-417: a teleport, not a walk).
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_faerie_idle_passive_team_id_ally.troy", EffectNameForOtherTeam = "lulu_faerie_idle_passive_team_id_enemy.troy", FOWTeamOverrideVar = "TeamID", BindObjectVar = "Owner", BoneName = "root", Flags = 0, FOWTeam = TEAM_UNKNOWN,
      SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
      UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "Base", DestVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetInvulnerable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetMagicImmune } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetSilenced } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetInvulnerable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetMagicImmune } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetSilenced } },
  { Function = BBSetVarInTable, Params = { DestVar = "Follow", SrcVar = "PixTarget", SrcVarTable = "CharVars" } },
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Follow", DestVar = "Pace" } },
  { Function = BBMath, Params = { Src1Var = "Pace", Src2Var = "Base", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Bonus",
      MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 25, DestVar = "Bonus", MathOp = MO_ADD } },
  { Function = BBIf, Params = { Src1Var = "Bonus", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIncStat, Params = { Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Bonus", Delta = 0 } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Follow", SrcVar = "PixTarget", SrcVarTable = "CharVars" } },
  { Function = BBIf, Params = { Src1Var = "PixAway", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Back", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "PixUntil", Src2VarTable = "CharVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Back", SrcValue = 1 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Follow", CompareOp = CO_IS_DEAD }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Back", SrcValue = 1 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Back", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Follow", AttackerVar = "Attacker", BuffName = "LuluFaerieAttackAid" } },
      { Function = BBSetVarInTable, Params = { DestVar = "PixAway", DestVarTable = "CharVars", SrcValue = 0 } },
      { Function = BBSetVarInTable, Params = { DestVar = "PixTarget", DestVarTable = "CharVars", SrcVar = "Attacker" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Follow", SrcVar = "Attacker" } },
      -- Riot (1.0.0.150/151 replays): both blinks of the return are bound to Pix (164 of 164 pairs 0.1 to 8 s after the cast), unlike the cast's first one.
      { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_faerie_blink.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
          SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
          UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "BlinkOut" } },
      { Function = BBGetUnitPosition, Params = { UnitVar = "Follow", PositionVar = "FollowPos" } },
      { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "FollowPos" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_faerie_blink.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
          SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
          UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "BlinkIn" } },
    } },
  } },
  { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Owner", ObjectVar2 = "Follow" } },
  { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 2000, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Follow", PositionVar = "FollowPos" } },
    { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "FollowPos" } },
  } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Follow", Distance = 120, OffsetAngle = 90, PositionVar = "Ride" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Anchor", SrcVar = "PixAnchor", SrcVarTable = "CharVars" } },
  { Function = BBTeleportToPosition, Params = { OwnerVar = "Anchor", CastPositionName = "Ride" } },
  { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Owner", ObjectVar2 = "Anchor" } },
  { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 40, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    -- Riot's 1.0.0.150/151 replays: within 1 s of Pix's Attack1/Attack2 each new path of Pix comes after a StopAnimation 0x28 "03 00" (hard
    -- stop, Blend false): 846 stops, all within 1.0 s of the clip, none on the ~300 paths 1.1 to 1.4 s after it (up to 4 per clip, one
    -- per update 0.26 s apart). The 1.0 s bound is read from those counts, not from a file.
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "PixAttackAt", Src2VarTable = "CharVars", Src1Value = 0, Src2Value = -100,
        DestVar = "SinceAttack", MathOp = MO_SUBTRACT } },
    { Function = BBIf, Params = { Src1Var = "SinceAttack", Value2 = 1.0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBStopCurrentOverrideAnimation, Params = { TargetVar = "Owner", AnimationName = "Attack1", Blend = true } },
    } },
    { Function = BBIssueOrder, Params = { WhomToOrderVar = "Owner", TargetOfOrderVar = "Anchor", Order = AI_MOVETO } },
  } },
  -- Riot's 1.0.0.150/151 replays: while Lulu is dead Pix gets an NpcDie 0x9B on every update (0.26 s, one or two), the answer of its
  -- LuluFairyAI OnOrder to an order with no living owner. So the order goes out on each update while the one it follows is dead.
  { Function = BBIf, Params = { Src1Var = "Follow", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBIssueOrder, Params = { WhomToOrderVar = "Owner", TargetOfOrderVar = "Anchor", Order = AI_MOVETO } },
  } },
}
