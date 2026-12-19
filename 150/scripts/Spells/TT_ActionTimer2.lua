-- NOT RETAIL. Vilemaw's rotation (1.0.0.150, the new Twisted Treeline; CharScriptTT_Spiderboss starts it). The 1.0.0.150 stubs give the
-- structure: CharScriptTT_Spiderboss preloads TT_ActionTimer; TT_ActionTimer preloads TT_ActionTimer2, TT_SpiderbossVortexCaster,
-- TT_SpiderbossVortexCD and TT_BossAttack2; TT_ActionTimer2 preloads TT_ActionTimer, TT_SpiderbossSmashCD, TT_SpiderbossSmashSequence and
-- TT_BossAttack2. The two timers hand over to each other as the Baron's 1.0.0.132 ActionTimer and ActionTimer2 do (Spells/ActionTimer.luaobj,
-- ActionTimer2.luaobj): when the timer ends, the closest visible enemy champion within Vilemaw's attack range (TT_Spiderboss.inibin
-- Data*AttackRange) is attacked, and the other timer starts: 1.5 s after an attack (the Baron's next ActionTimer, CharScriptWorm's
-- CharOnSpellCast), 0.5 s when there was nobody (ActionTimer.luaobj's poll). Reconstruction: the durations are the Baron's (the LoL wiki's
-- infobox gives Vilemaw an attack speed of 0.650, one attack each 1.54 s).
-- The special's cooldown is the buff the stub preloads (TT_SpiderbossVortexCD, TT_SpiderbossSmashCD). Reconstruction: 7 seconds, the Baron's
-- WrathCooldown (CharScriptWorm, 1.0.0.132), the one boss special cooldown of the shipped scripts; the spell records give none
-- (SpellData*Cooldown 0) and no 2012 source gives one.
NonDispellable = true
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Next", SrcValue = 0.5 } },
    { Function = BBGetAttackRange150, Params = { UnitVar = "Owner", DestVar = "Range" } },
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range",
        Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "Stealth", InclusiveBuffFilter = false },
        SubBlocks = {
      { Function = BBCanSeeTarget, Params = { ViewerVar = "Owner", TargetVar = "Unit", ResultVar = "CanSee" } },
      { Function = BBIf, Params = { Src1Var = "CanSee", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Next", SrcValue = 1.5 } },
        { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Unit" } },
        -- TT_ActionTimer2: the Smash (TT_SpiderbossSmashSequence) when its cooldown buff is gone and the champion is within reach of the slam,
        -- else an attack. Reconstruction: the slam waits while the Vortex still reels the champion (it would land where the reel started).
        { Function = BBDistanceBetweenObjects, Params = { DestVar = "Distance", ObjectVar1 = "Owner", ObjectVar2 = "Unit" } },
        { Function = BBSetVarInTable, Params = { DestVar = "Smash", SrcValue = false } },
        { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 500, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
          { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "TT_SpiderbossSmashCD" }, SubBlocks = {
            { Function = BBIfNotHasBuff, Params = { OwnerVar = "Unit", CasterVar = "Owner", BuffName = "TT_SpiderbossVortexStun" }, SubBlocks = {
              { Function = BBSetVarInTable, Params = { DestVar = "Smash", SrcValue = true } },
            } },
          } },
        } },
        { Function = BBIf, Params = { Src1Var = "Smash", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashCD", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 7, BuffVarsTable = "NextBuffVars", TickRate = 0,
            CanMitigateDuration = false, IsHiddenOnClient = true } },
          { Function = BBGetUnitPosition, Params = { UnitVar = "Unit", PositionVar = "SmashPos", PositionVarTable = "NextBuffVars" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpiderbossSmashSequence", BuffAddType = BUFF_REPLACE_EXISTING,
            StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
            CanMitigateDuration = false, IsHiddenOnClient = true } },
        } },
        { Function = BBElse, Params = { }, SubBlocks = {
          -- The attack: Vile Sting (TT_SpiderbossAttack2 "Melee1" or TT_SpiderbossAttack3 "Melee2", one at random) on a unit within reach, else
          -- Webbing (TT_SpiderbossAttack, "Vilemaw Ranged Attack"). Reconstruction: the reach is 500 units between the two bodies and the two
          -- stings are drawn at even odds (no source says how Vilemaw picks).
          { Function = BBDistanceBetweenObjects, Params = { DestVar = "Distance", ObjectVar1 = "Owner", ObjectVar2 = "Unit" } },
          { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 500, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBIf, Params = { Value1 = 0.5, CompareOp = CO_RANDOM_CHANCE_LESS_THAN }, SubBlocks = {
              { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
              SlotNumber = 2, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
              UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
            } },
            { Function = BBElse, Params = { }, SubBlocks = {
              { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
              SlotNumber = 1, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
              UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
            } },
          } },
          { Function = BBElse, Params = { }, SubBlocks = {
            { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Unit", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
              SlotNumber = 3, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
              UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
          } },
        } },
      } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_ActionTimer", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Next", BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
