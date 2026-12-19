-- Rengar, Unseen Predator (passive), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- From the brush or while stealthed, Rengar leaps at the target of his attack order when it is beyond his reach and within 600, and
-- attacks on landing (the order stands). Reconstruction: the 600 leap range (release guides), the leap speed (1500) and the landing
-- 100 short of the target; the target is read with BBGetAttackTarget (an Amberline native: the shipped scripts have no getter for it).
-- Wiki of October 2012: "This bonus lasts for ~0.5 second upon exiting brush or stealth": the state is the buff RengarNewPassiveBuff
-- (0.5 s, renewed while he is hidden), which also shows the player that the next attack leaps.
-- The Bonetooth Necklace trophies are not here.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "RengarNewPassiveBuffDash" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Hidden", SrcValue = false } },
    { Function = BBIsInBrush, Params = { UnitVar = "Owner", ResultVar = "Hidden" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Hidden", SrcValue = true } },
    } },
    { Function = BBIf, Params = { Src1Var = "Hidden", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassiveBuff",
          BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
          Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassiveBuff" }, SubBlocks = {
      { Function = BBGetAttackTarget, Params = { UnitVar = "Owner", DestVar = "Prey" } },
      -- No attack order: BBGetAttackTarget gives Nothing, which is not a unit to test.
      { Function = BBIf, Params = { Src1Var = "Prey", Src2Var = "Nothing", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Prey", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Prey", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
            { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Owner", ObjectVar2 = "Prey" } },
            -- Bonetooth Necklace (Items/3166.lua): 150 more with 9 trophies.
            { Function = BBSetVarInTable, Params = { DestVar = "LeapRange", SrcValue = 600 } },
            { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "RengarTrophyStacks", DestVar = "Trophies" } },
            { Function = BBIf, Params = { Src1Var = "Trophies", Value2 = 9, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
              { Function = BBSetVarInTable, Params = { DestVar = "LeapRange", SrcValue = 750 } },
            } },
            { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 250, CompareOp = CO_GREATER_THAN }, SubBlocks = {
              { Function = BBIf, Params = { Src1Var = "Gap", Src2Var = "LeapRange", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
                { Function = BBGetUnitPosition, Params = { UnitVar = "Prey", PositionVar = "PreyPos" } },
                { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "PreyPos" } },
                { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Value = 100, DestVar = "Leap", MathOp = MO_SUBTRACT } },
                { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Leap", OffsetAngle = 0,
                    PositionVar = "Landing", PositionVarTable = "NextBuffVars" } },
                { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassiveBuffDash",
                    BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
                    Duration = 0.75, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
              } },
            } },
          } },
        } },
      } },
    } },
  } },
}
