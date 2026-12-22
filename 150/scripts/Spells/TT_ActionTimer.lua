-- NOT RETAIL. Vilemaw's rotation (1.0.0.150, the new Twisted Treeline; CharScriptTT_Spiderboss starts it). The 1.0.0.150 stubs give the
-- structure: CharScriptTT_Spiderboss preloads TT_ActionTimer; TT_ActionTimer preloads TT_ActionTimer2, TT_SpiderbossVortexCaster,
-- TT_SpiderbossVortexCD and TT_BossAttack2; TT_ActionTimer2 preloads TT_ActionTimer, TT_SpiderbossSmashCD, TT_SpiderbossSmashSequence and
-- TT_BossAttack2. The two timers hand over to each other as the Baron's 1.0.0.132 ActionTimer and ActionTimer2 do; both run the same choice.
-- What Riot's server did (the one Vilemaw fight of the LoLReplay replays, 1.0.0.151 spectator 0b45a6be, 20:09-20:21; 1.0.0.151 changed only
-- Vilemaw's starting damage and health, patch notes V1.0.0.151):
--   * Vilemaw never turns (no facing packet; it keeps its spawn facing, out of the lair). It aims by animation: the 1.0.0.150 TT_Spiderboss.blnd
--     has Attack1 in five aims (Attack1_Left, _HalfLeft, Attack1, _HalfRight, _Right) and Melee1, Melee2 and Smash in three, and before each
--     cast the server overrode the cast's animation with the aim of the target (SetAnimStates 0x68: attack1 -> Attack1 at Ezreal in front,
--     attack1 -> Attack1_Left, melee1 -> Melee1_Left, melee2 -> Melee2_Left at Galio 33 degrees to Vilemaw's left), and idle1 -> Aggro_Idle1
--     from the first cast until its death.
--   * Beyond the reach of its stings: Webbing (TT_SpiderbossAttack), one every 1.56 s.
--   * Within reach: Vile Sting as a pair, Melee1 (TT_SpiderbossAttack2) then Melee2 (TT_SpiderbossAttack3) 0.52 s later; the next action 1.82 s
--     after Melee1. After the pair, the Smash three times in a row, 1.82 s apart (PlayAnimation Smash_2 with no cast answer), then a pair again.
--     The mobafire guide of January 2013 describes it: "He will occasionally gain a bunch of attack speed and hit someone with a bunch of quick
--     strikes".
--   * The Vortex was not cast in that fight (12 s, three champions, from range and within reach).
-- Reconstruction (one fight is all there is): the reach of the stings is 500 between the centres (Riot: Webbing at 473-654, the pair at 347);
-- the aims split the angle off the facing halfway between the aims' own directions (the left aims strike 32-35 degrees off: +-17.25 for three
-- aims, +-8.6 and +-25.9 for five); the timer waits 1.5 s after Webbing and 1.76 s after a pair or a Smash, which
-- this server's step turns into Riot's 1.56 s and 1.82 s; the Smash comes back 15 s after its first slam's cast
-- (TT_SpiderbossSmashCD) and only after a pair; the Vortex (TT_SpiderbossVortexCD) is ready 20 s after the first hit, then every 20 s, cast
-- only at a champion beyond reach inside its cone (the WebReel animation has one aim), and the next action comes 2.2 s later (its cast 0.8 s and
-- channel 1.4 s). With nobody within Vilemaw's attack range (TT_Spiderboss.inibin Data*AttackRange 1200), or once Leashed.luaobj has given its
-- target up, the timer polls each 0.5 s (the Baron's ActionTimer.luaobj) and Vilemaw idles again. That the rotation follows Leashed's target is a
-- reconstruction too: no replay shows a Vilemaw fight that was abandoned (the 1.0.0.132 Baron's ActionTimer looks at no target).
NonDispellable = true
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Next", SrcValue = 0.5 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = false } },
    { Function = BBGetAttackRange150, Params = { UnitVar = "Owner", DestVar = "Range" } },
    -- Vilemaw fights while Leashed.luaobj holds a target for it: from a hit until the target is given up (out of attack range, out of sight or dead,
    -- with nobody else who hit it near). A champion that only walks by is not attacked.
    { Function = BBGetAttackTarget, Params = { UnitVar = "Owner", DestVar = "Held" } },
    { Function = BBIf, Params = { Src1Var = "Held", Src2Var = "Nothing", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range",
          Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "Stealth", InclusiveBuffFilter = false },
          SubBlocks = {
        { Function = BBCanSeeTarget, Params = { ViewerVar = "Owner", TargetVar = "Unit", ResultVar = "CanSee" } },
        { Function = BBIf, Params = { Src1Var = "CanSee", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = true } },
          -- In combat Vilemaw idles with Aggro_Idle1 (Riot: idle1 -> Aggro_Idle1 from its first cast).
          { Function = BBIf, Params = { Src1Var = "Aggro", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
            { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "Aggro_Idle1", OwnerVar = "Owner" } },
            { Function = BBSetVarInTable, Params = { DestVar = "Aggro", DestVarTable = "CharVars", SrcValue = true } },
          } },
          -- The aim: the champion's angle off Vilemaw's facing (negative: to Vilemaw's left), and the distance between the centres (Riot's distances below are centre to centre).
          { Function = BBGetOffsetAngle, Params = { UnitVar = "Owner", OffsetPointVar = "Unit", OutputAngleVar = "Angle" } },
          { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "UnitPos" } },
          { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Distance", ObjectVar = "Owner", PointVar = "UnitPos" } },
          { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 500, CompareOp = CO_GREATER_THAN }, SubBlocks = {
            -- Beyond reach: the Vortex when it is ready and the champion is inside its cone, else Webbing.
            { Function = BBSetVarInTable, Params = { DestVar = "Vortex", SrcValue = false } },
            { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "TT_SpiderbossVortexCD" }, SubBlocks = {
              { Function = BBGetSpellEffect, Params = { DestVar = "Cone", SpellName = "TT_SpiderbossVortex", DataField = "CastConeAngle" } },
              { Function = BBMath, Params = { Src1Var = "Cone", Src1Value = 0, Src2Value = 0.5, DestVar = "Half", MathOp = MO_MULTIPLY } },
              { Function = BBMath, Params = { Src1Var = "Cone", Src1Value = 0, Src2Value = -0.5, DestVar = "NegHalf", MathOp = MO_MULTIPLY } },
              { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "Half", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
                { Function = BBIf, Params = { Src1Var = "Angle", Src2Var = "NegHalf", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
                  { Function = BBSetVarInTable, Params = { DestVar = "Vortex", SrcValue = true } },
                } },
              } },
            } },
            { Function = BBIf, Params = { Src1Var = "Vortex", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossVortexCD", BuffAddType = BUFF_REPLACE_EXISTING,
                StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 20, BuffVarsTable = "NextBuffVars", TickRate = 0,
                CanMitigateDuration = false, IsHiddenOnClient = true } },
              { Function = BBSetVarInTable, Params = { DestVar = "Next", SrcValue = 2.2 } },
              { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
                SlotNumber = 0, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
                UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
            } },
            { Function = BBElse, Params = { }, SubBlocks = {
              -- Webbing (TT_SpiderbossAttack, Data*Spell4, AnimationName Attack1) in one of the five aims.
              { Function = BBIf, Params = { Src1Var = "Angle", Value2 = -25.9, CompareOp = CO_LESS_THAN }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_Left", OwnerVar = "Owner" } },
              } },
              { Function = BBElseIf, Params = { Src1Var = "Angle", Value2 = -8.6, CompareOp = CO_LESS_THAN }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_HalfLeft", OwnerVar = "Owner" } },
              } },
              { Function = BBElseIf, Params = { Src1Var = "Angle", Value2 = 8.6, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Attack1", OwnerVar = "Owner" } },
              } },
              { Function = BBElseIf, Params = { Src1Var = "Angle", Value2 = 25.9, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_HalfRight", OwnerVar = "Owner" } },
              } },
              { Function = BBElse, Params = { }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_Right", OwnerVar = "Owner" } },
              } },
              { Function = BBSetVarInTable, Params = { DestVar = "Next", SrcValue = 1.5 } },
              { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
                SlotNumber = 3, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
                UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
            } },
          } },
          { Function = BBElse, Params = { }, SubBlocks = {
            -- Within reach: the rest of a Smash series, a new series after a pair of stings, else a pair of stings.
            { Function = BBSetVarInTable, Params = { DestVar = "Next", SrcValue = 1.76 } },
            { Function = BBSetVarInTable, Params = { DestVar = "Smash", SrcValue = false } },
            { Function = BBIf, Params = { Src1Var = "SmashesLeft", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
              { Function = BBSetVarInTable, Params = { DestVar = "Smash", SrcValue = true } },
              { Function = BBMath, Params = { Src1Var = "SmashesLeft", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, DestVar = "SmashesLeft",
                DestVarTable = "CharVars", MathOp = MO_SUBTRACT } },
            } },
            { Function = BBElseIf, Params = { Src1Var = "Stung", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
              { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "TT_SpiderbossSmashCD" }, SubBlocks = {
                { Function = BBSetVarInTable, Params = { DestVar = "Smash", SrcValue = true } },
                { Function = BBSetVarInTable, Params = { DestVar = "SmashesLeft", DestVarTable = "CharVars", SrcValue = 2 } },
                { Function = BBSetVarInTable, Params = { DestVar = "Stung", DestVarTable = "CharVars", SrcValue = false } },
                { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashCD", BuffAddType = BUFF_REPLACE_EXISTING,
                  StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 15, BuffVarsTable = "NextBuffVars", TickRate = 0,
                  CanMitigateDuration = false, IsHiddenOnClient = true } },
              } },
            } },
            { Function = BBIf, Params = { Src1Var = "Smash", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
              -- The Smash (TT_SpiderbossSmashSequence): Smash_1 in front, Smash_2 to the left (Riot), Smash_3 to the right, in the order of the
              -- manifest's TT_Spiderboss_Smash, _Smash_Left, _Smash_Right; its slams strike 34.5 degrees to that side (Riot, left), or straight ahead.
              { Function = BBSetVarInTable, Params = { DestVar = "SmashAnim", DestVarTable = "NextBuffVars", SrcValue = "Smash_1" } },
              { Function = BBSetVarInTable, Params = { DestVar = "SmashAngle", DestVarTable = "NextBuffVars", SrcValue = 0 } },
              { Function = BBIf, Params = { Src1Var = "Angle", Value2 = -17.25, CompareOp = CO_LESS_THAN }, SubBlocks = {
                { Function = BBSetVarInTable, Params = { DestVar = "SmashAnim", DestVarTable = "NextBuffVars", SrcValue = "Smash_2" } },
                { Function = BBSetVarInTable, Params = { DestVar = "SmashAngle", DestVarTable = "NextBuffVars", SrcValue = -34.5 } },
              } },
              { Function = BBIf, Params = { Src1Var = "Angle", Value2 = 17.25, CompareOp = CO_GREATER_THAN }, SubBlocks = {
                { Function = BBSetVarInTable, Params = { DestVar = "SmashAnim", DestVarTable = "NextBuffVars", SrcValue = "Smash_3" } },
                { Function = BBSetVarInTable, Params = { DestVar = "SmashAngle", DestVarTable = "NextBuffVars", SrcValue = 34.5 } },
              } },
              { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashSequence", BuffAddType = BUFF_REPLACE_EXISTING,
                StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1.25, BuffVarsTable = "NextBuffVars", TickRate = 0,
                CanMitigateDuration = false, IsHiddenOnClient = true } },
            } },
            { Function = BBElse, Params = { }, SubBlocks = {
              -- A pair of Vile Stings: Melee1 (TT_SpiderbossAttack2, Data*Spell3) now, Melee2 (TT_SpiderbossAttack3, Data*Spell2) 0.52 s later
              -- (TT_SpiderbossStingTimer), both in the champion's aim.
              { Function = BBIf, Params = { Src1Var = "Angle", Value2 = -17.25, CompareOp = CO_LESS_THAN }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Melee1", OverrideAnim = "Melee1_Left", OwnerVar = "Owner" } },
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Melee2", OverrideAnim = "Melee2_Left", OwnerVar = "Owner" } },
              } },
              { Function = BBElseIf, Params = { Src1Var = "Angle", Value2 = 17.25, CompareOp = CO_GREATER_THAN }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Melee1", OverrideAnim = "Melee1_Right", OwnerVar = "Owner" } },
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Melee2", OverrideAnim = "Melee2_Right", OwnerVar = "Owner" } },
              } },
              { Function = BBElse, Params = { }, SubBlocks = {
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Melee1", OverrideAnim = "Melee1", OwnerVar = "Owner" } },
                { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Melee2", OverrideAnim = "Melee2", OwnerVar = "Owner" } },
              } },
              { Function = BBSetVarInTable, Params = { DestVar = "Stung", DestVarTable = "CharVars", SrcValue = true } },
              { Function = BBSetVarInTable, Params = { DestVar = "Victim", DestVarTable = "NextBuffVars", SrcVar = "Unit" } },
              { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossStingTimer", BuffAddType = BUFF_REPLACE_EXISTING,
                StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.52, BuffVarsTable = "NextBuffVars", TickRate = 0,
                CanMitigateDuration = false, IsHiddenOnClient = true } },
              { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
                SlotNumber = 2, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
                UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
            } },
          } },
        } },
      } },
    } },
    -- Nobody to fight: Vilemaw idles again.
    { Function = BBIf, Params = { Src1Var = "Found", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Aggro", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Aggro", DestVarTable = "CharVars", SrcValue = false } },
      } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_ActionTimer2", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Next", BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
