-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Volatile Spiderling: a spiderling (EliseSpiderling, idle, untargetable) walks to the target point, up to CastRange (950), at 460 (the
-- spiderling record's speed), and explodes when an enemy comes within 100 of it or when its hidden EliseHumanWBoom ends (2.5 s; Riot's
-- 1.0.0.150 traffic: the buff, Elise its caster, is added 0.10-0.13 s after the cast and the burst comes with its removal, 2.6-2.7 s
-- after it at the latest; the record's Effect4 is 3): Effect3 (75-275) + Coefficient
-- (0.8) ability power magic damage to the enemies within CastRadius (235). A hit readies a spiderling. Reconstruction, after the 4.14
-- traffic the RiotZed 4.17 kit records (git.riotzed.com/RiotZed/server-public, MIT, content/kits/authored/elise.lua): it turns to the
-- closest enemy within 500 as it goes, explodes within 100 of it, cannot be damaged, glows green for its team and red for the other.
-- Its speed is the spiderling record's.
-- The explosion effect is created on the ground where the spiderling is, bound to no unit (as the RiotZed kit creates it): the
-- spiderling dies in the same frame, and an effect bound to it went with it (0.1.10: it walked, then vanished with no explosion).
SelfExecuteBuildingBlocks = {
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Start" } },
  { Function = BBDistanceBetweenPoints, Params = { Point1Var = "Start", Point2Var = "TargetPos", DestVar = "Reach" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", Effect = 0, DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Reach", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0, PositionVar = "TargetPos" } },
  } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { PosVar = "Start", Invulnerable = false, MagicImmune = false, AiScript = "idle.lua", Placemarker = false, DestVar = "Volatile", TeamVar = "TeamID", GoldRedirectTargetVar = "Owner", VisibilitySize = 0, IgnoreCollision = false, Name = "VolatileSpiderling", Skin = "EliseSpiderling", Team = TEAM_CASTER, Silenced = true, Rooted = false, Stunned = false } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "TargetPos", SrcVar = "TargetPos" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Rank" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Rank", SrcVar = "Rank" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Volatile", AttackerVar = "Owner", BuffName = "EliseHumanW", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 3.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1 } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_volatile_spiderling_cas.troy", BindObjectVar = "Volatile", TargetObjectVar = "Volatile", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "TargetPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Rank", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Exploded", SrcValue = 0 } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetInvulnerable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Elise", BuffName = "EliseHumanWBoom", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 2.5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_Human_Volatile_green.troy", EffectNameForOtherTeam = "Elise_Human_Volatile_red.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_OWNER, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBMove, Params = { UnitVar = "Owner", TargetVar = "TargetPos", TargetVarTable = "InstanceVars", Speed = 460, Gravity = 0, IdealDistance = 0, MoveBackBy = 0, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER, MovementOrdersFacing = FACE_MOVEMENT_DIRECTION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { Status = SetInvulnerable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 10000, DamageType = TRUE_DAMAGE, SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Exploded", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Trigger", SrcValue = 0 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Closest", SrcValue = 501 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 0 } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Elise", CenterVar = "Owner", Range = 500, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "Unit", DestVar = "Gap" } },
      { Function = BBIf, Params = { Src1Var = "Gap", Src2Var = "Closest", CompareOp = CO_LESS_THAN }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Closest", SrcVar = "Gap" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Prey", SrcVar = "Unit" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 1 } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Found", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Closest", Value2 = 100, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Trigger", SrcValue = 1 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Prey", Src2Var = "Seeking", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Seeking", SrcVar = "Prey" } },
          { Function = BBMoveToUnit, Params = { UnitVar = "Owner", TargetVar = "Prey", Speed = 460, Gravity = 0, MoveBackBy = 0, MaxTrackDistance = 1000, MovementType = FURTHEST_WITHIN_RANGE, MovementOrdersType = CANCEL_ORDER } },
        } },
      } },
    } },
    { Function = BBSetVarInTable, Params = { DestVar = "Rank", SrcVar = "Rank", SrcVarTable = "InstanceVars" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "EliseHumanWBoom" }, SubBlocks = {
      
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Trigger", SrcValue = 1 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Trigger", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Exploded", SrcValue = 1 } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 3, SpellName = "EliseHumanW", LevelVar = "Rank" } },
      { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1, SpellName = "EliseHumanW" } },
      { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Elise", DestVar = "AbilityPower" } },
      { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
      { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Radius", Effect = 0, DataField = "CastRadius", SpellName = "EliseHumanW" } },
      { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "BlastPos" } },
      { Function = BBGetTeamID, Params = { TargetVar = "Elise", DestVar = "TeamID" } },
      -- The spiderling is the effect's target, unbound (1.0.0.150/151 replays: 198 of 198); skin 1 has its own burst (85, no base one).
      { Function = BBGetSkinID, Params = { UnitVar = "Elise", SkinIDVar = "EliseSkin" } },
      { Function = BBIf, Params = { Src1Var = "EliseSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_volatile_detonate_skin01.troy", BindObjectVar = "Nothing", PosVar = "BlastPos", TargetObjectVar = "Owner", TargetPosVar = "BlastPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 200, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_volatile_detonate.troy", BindObjectVar = "Nothing", PosVar = "BlastPos", TargetObjectVar = "Owner", TargetPosVar = "BlastPos", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 200, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = 0 } },
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Elise", CenterVar = "Owner", Range = 0, RangeVar = "Radius", Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
        { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
        { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Elise", CallForHelpAttackerVar = "Elise", Damage = 0, DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = 1 } },
      } },
      { Function = BBIf, Params = { Src1Var = "Struck", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
          { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
            { Function = BBGetSpellEffect, Params = { DestVar = "MaxBrood", Effect = 5, SpellName = "EliseR", LevelVar = "RLevel" } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Elise", AttackerVar = "Elise", BuffName = "EliseSpiderlingsReady", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 0, MaxStackVar = "MaxBrood", NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
          } },
        } },
      } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Elise", BuffName = "EliseHumanWBoom", ResetDuration = 0 } },
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
