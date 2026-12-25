-- Syndra, Force of Will: the throw (see SyndraW.lua). NOT RETAIL: written for Amberline.
-- The object flies to the point (at most CastRange away) and lands; a placemarker there carries the blast (this script as its buff, for
-- the flight's time). Effects as the 1.0.0.150 stub SyndraWDebuff preloads them: Syndra_W_cas on the object's root bone at the throw,
-- Syndra_W_land on it where it lands (154 of 154 landings) and Syndra_W_hit on each unit struck (the W5 names at rank 5).
-- Reconstruction (RiotZed 4.17, MIT, read for the sequence): the clip Spell2_throw; the object is moved by an arcing dash, its speed and
-- gravity measured on Riot's throws (the steps below), and the blast goes off as it lands; a thrown minion leaves the hold
-- before the blast and takes it like any unit there.
-- V1.0.0.150: "Grab time reduced to 0.25 seconds from 0.33. Throw commands given during the grab time now execute immediately after the
-- grab finishes." A throw pressed before CharVars.SyndraGrabEnd (SyndraWTooltip.lua) is kept with its point and cast again by the hold's
-- buff when the grab ends.
local Throw = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Distance", SrcVar = "Range" } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0,
        PositionVar = "TargetPos" } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Throw", ObjectVar = "Held", PointVar = "TargetPos" } },
  -- The dash's speed and gravity go by steps of the distance the object flies, one every 100 units from 300 on. Riot's 266 throws of 300 units
  -- and more (1.0.0.147 to 154 replays, 46 of them in 1.0.0.150, the start read from the 0x61's own position): 247 on their step, all 46 in
  -- 1.0.0.150. Most of the others leave 0.2 to 0.3 s after the grab, the object still on its way to her. Under 300 there are 15 throws alone
  -- (105-159, 193-198, 238-266, 272-293): the limits 175, 220 and 270 between them are fitted.
  { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1600 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 20 } },
  { Function = BBIf, Params = { Src1Var = "Throw", Value2 = 175, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 800 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 550 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 220, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 800 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 350 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 270, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 800 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 275 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 300, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 800 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 200 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 400, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1025 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 175 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 500, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1100 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 135 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 600, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1200 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 110 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 700, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1200 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 75 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 800, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1300 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 62 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 900, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1400 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 57 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 1000, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1500 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 47 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 1100, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1500 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 35 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Throw", Value2 = 1200, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", SrcValue = 1500 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Gravity", SrcValue = 30 } },
  } },
  { Function = BBMath, Params = { Src1Var = "Throw", Src2Var = "Speed", Src1Value = 0, Src2Value = 0, DestVar = "Flight", MathOp = MO_DIVIDE } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Thrown", DestVarTable = "NextBuffVars", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Kind", DestVarTable = "NextBuffVars", SrcVar = "SyndraHeldKind", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Thrown", DestVarTable = "CharVars", SrcValue = 1 } },
  -- Riot (replay 1.0.0.1501 ac137bec, 62 throws): Syndra_W_tar1 and Syndra_W_tar2 on the thrown object aimed at Syndra (W5 at rank 5);
  -- they and Syndra_W_cas are killed when the object lands (three FXKill at the landing). Left alive they stayed drawn on a living object.
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", TargetBoneName = "Bird_head", EffectName = "Syndra_W5_tar1.troy", Flags = 0, EffectIDVar = "ThrowFx1", EffectIDVarTable = "NextBuffVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", TargetBoneName = "Bird_head", EffectName = "Syndra_W5_tar2.troy", Flags = 0, EffectIDVar = "ThrowFx2", EffectIDVarTable = "NextBuffVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", TargetBoneName = "Bird_head", EffectName = "Syndra_W_tar1.troy", Flags = 0, EffectIDVar = "ThrowFx1", EffectIDVarTable = "NextBuffVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "spine", TargetBoneName = "Bird_head", EffectName = "Syndra_W_tar2.troy", Flags = 0, EffectIDVar = "ThrowFx2", EffectIDVarTable = "NextBuffVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "root", EffectName = "Syndra_W5_cas.troy", Flags = 0, EffectIDVar = "CasFx", EffectIDVarTable = "NextBuffVars",
        TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Held", BoneName = "root", EffectName = "Syndra_W_cas.troy", Flags = 0, EffectIDVar = "CasFx", EffectIDVarTable = "NextBuffVars",
        TargetObjectVar = "Held", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  -- The Ancient Golem gives her mana as she throws it (SyndraW.lua).
  { Function = BBIf, Params = { Src1Var = "SyndraHeldGolem", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeldGolem", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraWMana",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Held", AttackerVar = "Owner", BuffName = "SyndraWHeld" } },
  { Function = BBMove, Params = { UnitVar = "Held", TargetVar = "TargetPos", Speed = 0, SpeedVar = "Speed", Gravity = 0, GravityVar = "Gravity",
      MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING,
      IdealDistance = 0 } },
  -- The blast waits one server step (1/30 s) past the flight, so the dash has set the object down on the point when it goes off.
  { Function = BBMath, Params = { Src1Var = "Flight", Src1Value = 0, Src2Value = 0.034, DestVar = "BlastAt", MathOp = MO_ADD } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Owner", BuffName = "SyndraWCast",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "BlastAt", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraWTooltip" } },
}
SelfExecuteBuildingBlocks = {
  -- Riot's 1.0.0.150/151 servers played Spell2_throw with the cast (0 s), also when the throw waits for the end of the grab.
  { Function = BBIf, Params = { Src1Var = "SyndraThrowRefire", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraThrowRefire", DestVarTable = "CharVars", SrcValue = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_throw", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "SyndraGrabEnd", Src2VarTable = "CharVars", CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraThrowPos", DestVarTable = "CharVars", SrcVar = "TargetPos" } },
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraThrowPending", DestVarTable = "CharVars", SrcValue = 1 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = Throw },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ThrowFx1", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ThrowFx2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "CasFx", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "LandPos" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Thrown", SrcVar = "Thrown", SrcVarTable = "InstanceVars" } },
  -- Riot sent no teleport at the landing (its throw dash ends there). Only an object its dash did not bring to the point (a wall on the way)
  -- is put on it, so the client is not made to jump the object it already drew landing.
  -- A sphere Scatter the Weak pushed in its flight goes on with that push (Riot 1.0.0.152: a sphere thrown 0.36 s before the E was struck at 0.56
  -- of its 0.58 s flight, pushed, and not brought back).
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Thrown", CasterVar = "Attacker", BuffName = "SyndraEImmunity" }, SubBlocks = {
    { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Miss", ObjectVar = "Thrown", PointVar = "LandPos" } },
    { Function = BBIf, Params = { Src1Var = "Miss", Value2 = 10, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBTeleportToPosition, Params = { OwnerVar = "Thrown", CastPositionName = "LandPos" } },
    } },
  } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Thrown", AttackerVar = "Thrown", BuffName = "SyndraWBuff" } },
  -- 275, not the record's CastRadius (210, the aiming circle). Riot's 1.0.0.1501 and 151 replays: 156 units hit, up to 272 from the landing;
  -- the 1.0.0.146 to 149 replays: 76 more, up to 275. No patch note names this radius.
  { Function = BBSetVarInTable, Params = { DestVar = "Radius", SrcValue = 275 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraW", Effect = 2, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraW", DataField = "Coefficient" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "SyndraW", Effect = 1, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
      MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "SlowTime", SpellName = "SyndraW", Effect = 4, LevelVar = "Level" } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "SlowTime", Src1Value = 0, Src2Value = 1.3333333, DestVar = "SlowTime", MathOp = MO_MULTIPLY } },
  } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Thrown", EffectName = "Syndra_W5_land.troy", Flags = 0, EffectIDVar = "LandFx",
        TargetObjectVar = "Thrown", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Thrown", EffectName = "Syndra_W_land.troy", Flags = 0, EffectIDVar = "LandFx",
        TargetObjectVar = "Thrown", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "LandPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBIf, Params = { Src1Var = "Level", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "Syndra_W5_hit.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "Syndra_W_hit.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Attacker", BuffName = "SyndraWSlow",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
          DurationVar = "SlowTime", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
    } },
  } },
}
