-- NOT RETAIL. Leap, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. Kha'Zix leaps to the clicked point, at most
-- KhazixE's CastRangeDisplayOverride away (600 in the 150 data; its CastRange is 25000), and on landing every enemy within KhazixE's cast
-- radius takes Effect1 (+ Coefficient x bonus attack damage) physical damage (150 tooltip). The leap's speed and gravity depend on its
-- length, as Riot's 150/151 server (below). While he flies he carries this script's buff, KhazixE; its
-- BuffOnMoveEnd is the landing. The evolved Wings is KhazixELong.lua.
-- What the client is shown: the script plays Spell3 at the cast; khazix_e_cas.troy trails from the bone "root" (the effect and the
-- bone name the 150 file preloads); 0.2 s before the landing Spell3_landing blends in (also once evolved), and the landing plays Spell3_standup
-- (clips of the 150 animation file, with their _evo twins once Wings is evolved; the order and the quarter second are the RiotZed public
-- source's, from 4.17 traffic).
-- The KhazixE record is an instant cast (SpellData Flags bit 2): the client does not play the take-off clip by itself, so the script
-- plays Spell3 at the cast (the record; RiotZed 4.17 traffic plays Spell3, or Spell3_evo once Wings is evolved), without a blend: Riot's
-- 1.0.0.151 servers send it with the no-blend bit 0x80 (141 of 141 casts), so the leap clip starts at once instead of fading in from the run.
-- The buff's TickRate is one server step (0.03 under the 33 ms step): BuffOnUpdateActions without a TickRate runs every 0.25 s, and the
-- landing clip then started 0.06 to 0.09 s before the landing instead of 0.2 s. Riot's 151 server plays it on the first 30 Hz step past
-- "flight time - 0.2 s" (334 leaps of the replays; at the cast itself for a leap shorter than 0.2 s).
-- At the landing Riot sends the standup clip with the flag word 0x280 (293 of 293; the 0x200 is Riot150Standup, a bit no other clip of
-- the replays carries), then stops the clips "Spell3" and "Spell3_landing" by name with a hard stop (296 of 296, also once evolved).
SelfExecuteBuildingBlocks = {
  {Function = BBGetCastSpellTargetPos, Params = {DestVar = "TargetPos"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Reach", DataField = "CastRangeDisplayOverride"}},
  {Function = BBDistanceBetweenObjectAndPoint, Params = {DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos"}},
  {Function = BBFaceDirection, Params = {TargetVar = "Owner", LocationVar = "TargetPos"}},
  {Function = BBIf, Params = {Src1Var = "Distance", Src2Var = "Reach", CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "TargetPos"}},
    {Function = BBSetVarInTable, Params = {DestVar = "Distance", SrcVar = "Reach"}},
  }},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", DestVarTable = "NextBuffVars", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION,
    SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetGameTime, Params = {SecondsVar = "Now"}},
  -- Riot's 1.0.0.150/151 server (278 leaps of KhazixE and KhazixELong in the replays, WaypointGroupWithSpeed 0x61) picks the speed and the
  -- gravity by the leap's length: under 100 400/480, under 150 800/240, under 245 975/125, under 350 1025/100, under 445 1100/80,
  -- under 525 1200/65, else 1200/40 (the edges are the middles between the shortest and longest leaps of each band; 525 is a choice
  -- between 519 and 533). Before: always 1210/40, so a short leap had almost no arc.
  {Function = BBIf, Params = {Src1Var = "Distance", Value2 = 100, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 400}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 480}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 150, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 800}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 240}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 245, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 975}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 125}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 350, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1025}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 100}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 445, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1100}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 80}},
  }},
  {Function = BBElseIf, Params = {Src1Var = "Distance", Value2 = 525, CompareOp = CO_LESS_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1200}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 65}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "LeapSpeed", SrcValue = 1200}},
    {Function = BBSetVarInTable, Params = {DestVar = "LeapGravity", SrcValue = 40}},
  }},
  {Function = BBMath, Params = {Src1Var = "Distance", Src2Var = "LeapSpeed", Src1Value = 0, Src2Value = 0, DestVar = "Travel", MathOp = MO_DIVIDE}},
  {Function = BBMath, Params = {Src1Var = "Travel", Src1Value = 0, Src2Value = 0.2, DestVar = "Travel", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "Now", Src2Var = "Travel", Src1Value = 0, Src2Value = 0, DestVar = "LandingClip", DestVarTable = "NextBuffVars",
    MathOp = MO_ADD}},
  {Function = BBPlayAnimation, Params = {AnimationName = "Spell3", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false}},
  -- Riot's 1.0.0.150/151 server launched KhazixEInvisMissile (ExtraSpell6, Empty.troy, speed 1000) from Kha'Zix toward the leap's point at the
  -- cast of every KhazixE and KhazixELong (141 of 141 in the replays), with no cast answer of its own, before Khazix_E_cas; the client was told
  -- of the units it crossed (LineMissileHitList) and of its end about 0.55 s later. Its end point is not read from the packet: the leap's
  -- point is a choice.
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
    OverrideCastPosition = false, SlotNumber = 5, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true,
    FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_e_cas.troy", Flags = 0, EffectIDVar = "Trail", EffectIDVarTable = "NextBuffVars", BoneName = "root", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixE", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0.03, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBMove, Params = {UnitVar = "Owner", TargetVar = "TargetPos", Speed = 0, SpeedVar = "LeapSpeed", Gravity = 0, GravityVar = "LeapGravity", MoveBackBy = 0,
    MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0,
    IdealDistanceVar = "Distance"}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "LandingPlayed", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_NOT_EQUAL}, SubBlocks = {
    {Function = BBGetGameTime, Params = {SecondsVar = "Now"}},
    {Function = BBIf, Params = {Src1Var = "Now", Src2Var = "LandingClip", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "LandingPlayed", DestVarTable = "InstanceVars", SrcValue = true}},
      {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Wings"}},
      {Function = BBIf, Params = {Src1Var = "Wings", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBPlayAnimation, Params = {AnimationName = "Spell3_landing", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false}},
      }},
      {Function = BBElse, Params = {}, SubBlocks = {
        {Function = BBPlayAnimation, Params = {AnimationName = "Spell3_landing", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false}},
      }},
    }},
  }},
}
BuffOnMoveEndBuildingBlocks = {
  -- Riot's 1.0.0.151 server killed khazix_e_cas at the landing, just before Khazix_E_land (295 of 295 leaps in 7 games, 0.26 to 0.58 s
  -- after the cast). The file's Mecha Kha'Zix emitters (Rocket_Glow_L/R, skin KhazixDroid) never end by themselves (e-life 65535), so
  -- without the kill a Mecha Kha'Zix kept his rocket glow for the rest of the game.
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars"}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Wings"}},
  {Function = BBIf, Params = {Src1Var = "Wings", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBPlayAnimation, Params = {AnimationName = "spell3_evo_standup", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false, Riot150Standup = true}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBPlayAnimation, Params = {AnimationName = "Spell3_standup", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false, Riot150Standup = true}},
  }},
  {Function = BBStopCurrentOverrideAnimation, Params = {TargetVar = "Owner", AnimationName = "Spell3", Blend = false}},
  {Function = BBStopCurrentOverrideAnimation, Params = {TargetVar = "Owner", AnimationName = "Spell3_landing", Blend = false}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "KhazixE"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 1, SpellName = "KhazixE", LevelVar = "Level", LevelVarTable = "InstanceVars"}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "ADRatio", Coefficient = 1, SpellName = "KhazixE"}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "TotalAD"}},
  {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAD"}},
  {Function = BBMath, Params = {Src1Var = "TotalAD", Src2Var = "BaseAD", Src1Value = 0, Src2Value = 0, DestVar = "BonusAD", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src2Var = "ADRatio", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Damage", Src2Var = "BaseDamage", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "khazix_e_land.troy", Flags = 0, EffectIDVar = "Land",
    TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Radius",
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
      DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Unit", EffectName = "khazix_e_unit_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
}
-- A leap that ends without its landing (the buff's 3 s run out, Kha'Zix dies) takes the trail down too; an effect already removed at
-- the landing is not killed twice (BbSpellHost).
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Trail", EffectIDVarTable = "InstanceVars"}},
}
