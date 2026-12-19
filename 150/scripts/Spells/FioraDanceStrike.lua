-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- One strike of Blade Waltz (see FioraDance), cast on Fiora herself by the strike before it: when its cast time has passed the unit she
-- was put beside (CharVars.FioraDanceVictim) takes the strike, with fiora_dance_tar.troy and the FioraDanceTarget mark (both preloaded by
-- the 150 file of this spell), and the next strike is cast. The dance ends after the last strike or when no enemy champion is in reach.
-- The second to fifth strikes play Spell4b to Spell4e of the 150 animation file after their cast (the RiotZed 4.17 kit's captured order);
-- the first plays the record's own Spell4a.
SelfExecuteBuildingBlocks = {
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDanceStatus" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "FioraDanceVictim", SrcVarTable = "CharVars" } },
    { Function = BBIf, Params = { Src1Var = "Victim", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Damage", SrcVar = "FioraDanceDamage", SrcVarTable = "CharVars" } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Victim", BuffName = "FioraDanceTarget", AttackerVar = "Owner" }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "FioraDanceRepeat", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
      } },
      { Function = BBApplyDamage, Params = { TargetVar = "Victim", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_dance_tar.troy", BindObjectVar = "Victim", TargetObjectVar = "Victim", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Victim", AttackerVar = "Owner", BuffName = "FioraDanceTarget", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 5, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
    } },
    { Function = BBMath, Params = { Src1Var = "FioraDanceStrikes", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVarTable = "CharVars", DestVar = "FioraDanceStrikes" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = false } },
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "First", SrcVar = "FioraDanceFirst", SrcVarTable = "CharVars" } },
        { Function = BBIf, Params = { Src1Var = "First", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBDistanceBetweenObjects, Params = { ObjectVar1 = "Owner", ObjectVar2 = "First", DestVar = "FirstGap" } },
          { Function = BBIf, Params = { Src1Var = "FirstGap", Value2 = 800, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "First" } },
            { Function = BBGetUnitPosition, Params = { UnitVar = "Victim", PositionVar = "VictimPos" } },
            { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
            { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "VictimPos", DestVar = "Reach" } },
            { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 50, MathOp = MO_SUBTRACT, DestVar = "Reach" } },
            { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Reach" } },
            { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "StrikePos" } },
            { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "StrikePos" } },
            { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
            { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "FioraDanceVictim", SrcVar = "Victim" } },
            { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "DanceLevel" } },
            { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", PosVar = "StrikePos", EndPosVar = "StrikePos", SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0, OverrideForceLevelVar = "DanceLevel", OverrideCoolDownCheck = true, FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
            { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
            } },
            { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBPlayAnimation, Params = { AnimationName = "Spell4c", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
            } },
            { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBPlayAnimation, Params = { AnimationName = "Spell4d", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
            } },
            { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBPlayAnimation, Params = { AnimationName = "Spell4e", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
            } },
            { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
          } },
        } },
      } },
      { Function = BBIf, Params = { Src1Var = "Struck", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBForEachUnitInTargetAreaRandom, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "FioraDanceRange", RangeVarTable = "CharVars", Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Victim", MaximumUnitsToPick = 1 }, SubBlocks = {
          { Function = BBGetUnitPosition, Params = { UnitVar = "Victim", PositionVar = "VictimPos" } },
          { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
          { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "VictimPos", DestVar = "Reach" } },
          { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 50, MathOp = MO_SUBTRACT, DestVar = "Reach" } },
          { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Reach" } },
          { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Reach", OffsetAngle = 0, PositionVar = "StrikePos" } },
          { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "StrikePos" } },
          { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "VictimPos" } },
          { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "FioraDanceVictim", SrcVar = "Victim" } },
          { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "DanceLevel" } },
          { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Owner", PosVar = "StrikePos", EndPosVar = "StrikePos", SlotType = ExtraSlots, SlotNumber = 1, OverrideForceLevel = 0, OverrideForceLevelVar = "DanceLevel", OverrideCoolDownCheck = true, FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = true, UpdateAutoAttackTimer = false } },
          { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBPlayAnimation, Params = { AnimationName = "Spell4b", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
          } },
          { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBPlayAnimation, Params = { AnimationName = "Spell4c", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
          } },
          { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBPlayAnimation, Params = { AnimationName = "Spell4d", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
          } },
          { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "FioraDanceStrikes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBPlayAnimation, Params = { AnimationName = "Spell4e", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
          } },
          { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = true } },
        } },
      } },
    } },
    { Function = BBIf, Params = { Src1Var = "Struck", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDanceStatus", ResetDuration = 0 } },
    } },
  } },
}
