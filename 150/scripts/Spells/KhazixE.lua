-- NOT RETAIL. Leap, 1.0.0.150 (Kha'Zix released in 1.0.0.148). The globals are the 150 file's. Kha'Zix leaps to the clicked point, at most
-- KhazixE's CastRangeDisplayOverride away (600 in the 150 data; its CastRange is 25000), and on landing every enemy within KhazixE's cast
-- radius takes Effect1 (+ Coefficient x bonus attack damage) physical damage (150 tooltip). The leap flies at 1210 with gravity 40, the
-- RiotZed public source's numbers for a full-range leap in 4.17 traffic. While he flies he carries this script's buff, KhazixE; its
-- BuffOnMoveEnd is the landing. The evolved Wings (KhazixELong) are not written.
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
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixE", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBMove, Params = {UnitVar = "Owner", TargetVar = "TargetPos", Speed = 1210, Gravity = 40, MoveBackBy = 0,
    MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION, IdealDistance = 0,
    IdealDistanceVar = "Distance"}},
}
BuffOnMoveEndBuildingBlocks = {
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
      PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Unit", EffectName = "khazix_e_unit_tar.troy", Flags = 0, EffectIDVar = "Hit",
      TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
}
