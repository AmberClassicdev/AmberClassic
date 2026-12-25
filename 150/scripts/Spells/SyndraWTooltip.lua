-- Syndra, Force of Will: the hold, on Syndra (see SyndraW.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The slot is the throw while it lasts, and the held object stays beside her. Reconstruction (RiotZed 4.17, MIT): the object is moved by
-- dashes to a point behind her right shoulder (about 190 away), checked every 0.5 s: a new dash when it is more than 25 from that point.
-- The grab, the first dash, takes 0.25 s (V1.0.0.150: "Grab time reduced to 0.25 seconds from 0.33"); a throw pressed during it waits for
-- its end (SyndraWCast.lua) and is cast here.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraWCast",
      TargetVar = "Owner" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
      OwnerVar = "Owner", BroadcastEvent = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Thrown", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "SyndraThrowPending", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.25, DestVar = "SyndraGrabEnd", DestVarTable = "CharVars", MathOp = MO_ADD } },
  { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  -- A held Dark Sphere is out of reach of her own Scatter the Weak (Riot 1.0.0.152 replay 5191ffaa: a sphere held right in front of her was neither struck
  -- nor pushed; SyndraEMissile.lua reads this buff), and a push it was in is over: a throw may be pushed again.
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Held", AttackerVar = "Owner", BuffName = "SyndraEImmunity" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Held", AttackerVar = "Owner", BuffName = "SyndraWHeld",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 6,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 190, OffsetAngle = 137, PositionVar = "Ride" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Gap", ObjectVar = "Held", PointVar = "Ride" } },
  { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 4, DestVar = "Speed", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 100, DestVar = "Speed", MathOp = MO_MAX } },
  { Function = BBMove, Params = { UnitVar = "Held", TargetVar = "Ride", Speed = 0, SpeedVar = "Speed", Gravity = 0, MoveBackBy = 0,
      MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING, IdealDistance = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "SyndraThrowPending", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Now", Src2Var = "SyndraGrabEnd", Src2VarTable = "CharVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "SyndraThrowPending", DestVarTable = "CharVars", SrcValue = 0 } },
      { Function = BBSetVarInTable, Params = { DestVar = "ThrowPos", SrcVar = "SyndraThrowPos", SrcVarTable = "CharVars" } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      -- SyndraWCast is CastType 1 in its data (it follows a unit): the cast goes to a placemarker at the point, as Draven Q and Ziggs Q do.
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "ThrowPos",
          Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
          IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Aim", GoldRedirectTargetVar = "Owner" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Aim", AttackerVar = "Owner", BuffName = "ExpirationTimer",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      { Function = BBSetVarInTable, Params = { DestVar = "SyndraThrowRefire", DestVarTable = "CharVars", SrcValue = 1 } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Aim", PosVar = "ThrowPos", EndPosVar = "ThrowPos",
          OverrideCastPosition = false, SlotNumber = 1, SlotType = SpellSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
          OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
          UpdateAutoAttackTimer = false } },
    } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  { Function = BBIf, Params = { Src1Var = "Held", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    -- Riot's 1.0.0.1501 server (replay ac137bec, 26 holds) moved the held object by one dash every 0.5 s (1 s when Syndra stood still), each
    -- slow enough to last most of the half second (215 to 695 a second). A new dash on every update while Syndra walked (0.05 s) restarted the
    -- object's dash each time, and the client drew it in jerks (owner, 20 December 2026). Choice: the dash takes 0.4 s (speed 2.5 x the gap).
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.5, TrackTimeVar = "LastFollow", TrackTimeVarTable = "InstanceVars",
        ExecuteImmediately = false }, SubBlocks = {
      { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 190, OffsetAngle = 137, PositionVar = "Ride" } },
      { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Gap", ObjectVar = "Held", PointVar = "Ride" } },
      { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 25, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 2.5, DestVar = "Speed", MathOp = MO_MULTIPLY } },
        { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 100, DestVar = "Speed", MathOp = MO_MAX } },
        { Function = BBMove, Params = { UnitVar = "Held", TargetVar = "Ride", Speed = 0, SpeedVar = "Speed", Gravity = 0, MoveBackBy = 0,
            MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = KEEP_CURRENT_FACING, IdealDistance = 0 } },
      } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraW",
      TargetVar = "Owner" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraHeldFx1", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraHeldFx2", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraHeldFx3", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraHeldFx4", EffectIDVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  -- Not thrown (the 5 s ran out, or Syndra died): the object is let go where it is.
  { Function = BBIf, Params = { Src1Var = "Thrown", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Held", AttackerVar = "Held", BuffName = "SyndraWBuff" } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Held", AttackerVar = "Owner", BuffName = "SyndraWHeld" } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", SpellName = "SyndraWCast", DataField = "Cooldown", DataFieldByLevel = true,
      LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MULTIPLY } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
}
