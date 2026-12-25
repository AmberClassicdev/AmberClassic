-- Rengar, Unseen Predator (passive), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- From the brush or while stealthed, Rengar leaps at the target of his attack order when it is 295 or more from him (centre to centre) and
-- within 600 between the bodies (730 between two champions' centres, where Riot's leaps without a trophy end: 748 at most), and
-- attacks on landing (the order stands). Reconstruction: the 600 leap range (release guides); the landing on the target (V1.0.0.146);
-- the arc's speed and height (RengarNewPassiveBuffDash.lua); the target is read with BBGetAttackTarget (an Amberline native: the shipped scripts have no getter for it).
-- Wiki of October 2012: "This bonus lasts for ~0.5 second upon exiting brush or stealth": the state is the buff RengarNewPassiveBuff
-- (0.5 s, renewed while he is hidden), which also shows the player that the next attack leaps. As Riot's server (1.0.0.151 replays, 751
-- adds): the buff is added once, 25000 s, when he gets hidden, and removed when the leap starts or (here) 0.5 s after he left the brush
-- or the stealth; it was renewed every frame at 0.5 s before.
-- The 295: the shortest of Riot's 349 leaps (1.0.0.150, 151 and 152 replays) is 296, and 30 of them are under 380. It was 250 between the
-- bodies before, 380 between two champions' centres: a target nearer than that, as he left the brush, got a walk and a plain attack.
-- The Bonetooth Necklace trophies are not here.
BuffOnUpdateActionsBuildingBlocks = {
  -- Unseen Predator's tooltip (Riot's replays, Rengar's buff slot 0): @f1@ = the leap range, 600.
  { Function = BBSetBuffToolTipVar, Params = { Value = 600, Index = 1 } },
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "RengarNewPassiveBuffDash" }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Hidden", SrcValue = false } },
    { Function = BBIsInBrush, Params = { UnitVar = "Owner", ResultVar = "Hidden" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Hidden", SrcValue = true } },
    } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBIf, Params = { Src1Var = "Hidden", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "LastHidden", DestVarTable = "InstanceVars", SrcVar = "Now" } },
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "RengarNewPassiveBuff" }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassiveBuff",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
            Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "LastHidden", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Out" } },
      { Function = BBIf, Params = { Src1Var = "Out", Value2 = 0.5, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassiveBuff" } },
      } },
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
            { Function = BBGetUnitPosition, Params = { UnitVar = "Prey", PositionVar = "PreyPos" } },
            { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "PreyPos", DestVar = "Length" } },
            { Function = BBIf, Params = { Src1Var = "Length", Value2 = 295, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
              { Function = BBIf, Params = { Src1Var = "Gap", Src2Var = "LeapRange", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
                { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "PreyPos" } },
                -- V1.0.0.146: "Now leaps directly on top of the target instead of slightly behind them".
                { Function = BBSetVarInTable, Params = { DestVar = "Landing", DestVarTable = "NextBuffVars", SrcVar = "PreyPos" } },
                { Function = BBSetVarInTable, Params = { DestVar = "Prey", DestVarTable = "NextBuffVars", SrcVar = "Prey" } },
                { Function = BBSetVarInTable, Params = { DestVar = "FromBrush", SrcValue = false } },
                { Function = BBIsInBrush, Params = { UnitVar = "Owner", ResultVar = "FromBrush" } },
                { Function = BBSetVarInTable, Params = { DestVar = "FromBrush", DestVarTable = "NextBuffVars", SrcVar = "FromBrush" } },
                -- Riot's server took the hidden state away as the leap starts (BuffRemove2 in the frame of Spell5, 1.0.0.151 replays).
                { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarNewPassiveBuff" } },
                -- And Thrill of the Hunt with it, not at the landing (1.0.0.150 and 1.0.0.151 replays).
                { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarR" } },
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
