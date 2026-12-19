-- NOT RETAIL. Unseen Threat, 1.0.0.150 (Kha'Zix released in 1.0.0.148). While no enemy unit's team sees Kha'Zix he gains KhazixPDamage;
-- his next basic attack on an enemy champion spends it for bonus magic damage and a 2 s slow (KhazixPSlow).
-- Numbers: the slow is KhazixPassive Effect2 (35 in the 150 data; the 1.0.0.154 notes: "Slow reduced to 25% from 35%"). The damage is
-- "15-220" by level before 1.0.0.154 (same notes); no source gives the steps, so this file goes in a straight line from 15 at level 1 to
-- 220 at level 18. The 50% ability power ratio is the RiotZed public source's (4.17, which it marks unknown). Both are this file's choice.
-- Evolutions: once the server marks Q, W or E evolved, this buff puts KhazixQLong, KhazixWLong or KhazixELong in the slot (BBSetSpell keeps
-- the rank; the cooldown left is put back, since BBSetSpell clears it; the RiotZed public source swaps the same way). Evolved Q adds KhazixQ Effect5 to his attack range (150 tooltip). Evolved E
-- resets Leap's cooldown on a champion kill or assist (150 tooltip). Each evolved slot also gets its 150 buff (KhazixQEvo, KhazixWEvo,
-- KhazixEEvo, KhazixREvo: the icon and tooltip of the evolution, and for R the evolved camouflage's own effect); CharScriptKhazix preloads them.
-- The Hunt is On!: once Kha'Zix and an enemy Rengar are both level 16 (contemporary player reports, September 2012; no 150 file gives the
-- moment), Kha'Zix gets KhazixHunt and Rengar KhazixHuntEnemy (KhazixHunt.lua says who wins what).
-- Isolated enemies near him are marked for his client (KhazixQAlone.lua).
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 0, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Name", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellName}},
    {Function = BBIf, Params = {Src1Var = "Name", Value2 = "KhazixQLong", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      {Function = BBGetSlotSpellInfo, Params = {DestVar = "Left", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
      {Function = BBSetSpell, Params = {SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixQLong", TargetVar = "Owner"}},
      {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
        {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Left", SlotNumber = 0, SlotType = SpellSlots,
          SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
      }},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 1, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Name", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellName}},
    {Function = BBIf, Params = {Src1Var = "Name", Value2 = "KhazixWLong", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      {Function = BBGetSlotSpellInfo, Params = {DestVar = "Left", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
      {Function = BBSetSpell, Params = {SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixWLong", TargetVar = "Owner"}},
      {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
        {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Left", SlotNumber = 1, SlotType = SpellSlots,
          SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
      }},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "Name", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellName}},
    {Function = BBIf, Params = {Src1Var = "Name", Value2 = "KhazixELong", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      {Function = BBGetSlotSpellInfo, Params = {DestVar = "Left", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
      {Function = BBSetSpell, Params = {SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixELong", TargetVar = "Owner"}},
      {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
        {Function = BBSetSlotSpellCooldownTimeVer2, Params = {Src = 0, SrcVar = "Left", SlotNumber = 2, SlotType = SpellSlots,
          SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = true}},
      }},
    }},
  }},
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "Seen", SrcValue = true}},
    {Function = BBForNClosestUnitsInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 25000,
      Flags = "AffectEnemies AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Viewer", MaximumUnitsToPick = 1,
      InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBCanSeeTarget, Params = {ViewerVar = "Viewer", TargetVar = "Owner", ResultVar = "Seen"}},
    }},
    {Function = BBIf, Params = {Src1Var = "Seen", Value2 = false, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
    }},
  }},
  -- Isolated enemies within 1000 of Kha'Zix get KhazixQAlone for 0.5 s, renewed on each update (the 1000 is this file's choice).
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
    {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 1000,
      Flags = "AffectEnemies AffectMinions AffectHeroes ", IteratorVar = "Prey", InclusiveBuffFilter = true}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Alone", SrcValue = true}},
      {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Prey", CenterVar = "Prey", Range = 350,
        Flags = "AffectFriends AffectMinions AffectHeroes AffectTurrets ", IteratorVar = "Near", InclusiveBuffFilter = true}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Near", Src2Var = "Prey", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
          {Function = BBSetVarInTable, Params = {DestVar = "Alone", SrcValue = false}},
        }},
      }},
      {Function = BBIf, Params = {Src1Var = "Alone", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Prey", AttackerVar = "Owner", BuffName = "KhazixQAlone", BuffAddType = BUFF_RENEW_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
      }},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 0, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixQEvo"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixQEvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 1, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixWEvo"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixWEvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixEEvo"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixEEvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixREvo"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixREvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixHunt"}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Nothing", BuffName = "KhazixHuntVictoryK"}, SubBlocks = {
      {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Nothing", BuffName = "KhazixHuntDefeatK"}, SubBlocks = {
        {Function = BBGetLevel, Params = {TargetVar = "Owner", DestVar = "MyLevel"}},
        {Function = BBIf, Params = {Src1Var = "MyLevel", Value2 = 16, CompareOp = CO_GREATER_THAN_OR_EQUAL}, SubBlocks = {
          {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "MyTeam"}},
          {Function = BBMath, Params = {Src2Var = "MyTeam", Src1Value = 300, Src2Value = 0, DestVar = "TheirTeam", MathOp = MO_SUBTRACT}},
          {Function = BBSetVarInTable, Params = {DestVar = "Rengar", SrcVar = "Owner"}},
          {Function = BBGetChampionBySkinName, Params = {Skin = "Rengar", TeamVar = "TheirTeam", DestVar = "Rengar"}},
          {Function = BBIf, Params = {Src1Var = "Rengar", Src2Var = "Owner", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
            {Function = BBGetLevel, Params = {TargetVar = "Rengar", DestVar = "HisLevel"}},
            {Function = BBIf, Params = {Src1Var = "HisLevel", Value2 = 16, CompareOp = CO_GREATER_THAN_OR_EQUAL}, SubBlocks = {
              {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixHunt", BuffAddType = BUFF_REPLACE_EXISTING,
                StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
                TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
              {Function = BBSpellBuffAdd, Params = {TargetVar = "Rengar", AttackerVar = "Owner", BuffName = "KhazixHuntEnemy", BuffAddType = BUFF_REPLACE_EXISTING,
                StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
                TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
            }},
          }},
        }},
      }},
    }},
  }},
}
BuffOnHitUnitBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
      {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", ResetDuration = 0}},
      {Function = BBGetLevel, Params = {TargetVar = "Owner", DestVar = "Level"}},
      {Function = BBMath, Params = {Src1Var = "Level", Src1Value = 0, Src2Value = 1, DestVar = "Steps", MathOp = MO_SUBTRACT}},
      {Function = BBMath, Params = {Src1Var = "Steps", Src1Value = 0, Src2Value = 205, DestVar = "Steps", MathOp = MO_MULTIPLY}},
      {Function = BBMath, Params = {Src1Var = "Steps", Src1Value = 0, Src2Value = 17, DestVar = "Steps", MathOp = MO_DIVIDE}},
      {Function = BBMath, Params = {Src1Var = "Steps", Src1Value = 0, Src2Value = 15, DestVar = "Damage", MathOp = MO_ADD}},
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0.5,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
      {Function = BBGetSpellEffect, Params = {DestVar = "SlowPercent", Effect = 2, SpellName = "KhazixPassive"}},
      {Function = BBMath, Params = {Src1Var = "SlowPercent", Src1Value = 0, Src2Value = -100, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
        MathOp = MO_DIVIDE}},
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KhazixPSlow", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 0, DestVar = "Claws"}},
  {Function = BBIf, Params = {Src1Var = "Claws", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel}},
    {Function = BBGetSpellEffect, Params = {DestVar = "Reach", Effect = 5, SpellName = "KhazixQ", LevelVar = "QLevel"}},
    {Function = BBIncStat, Params = {Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Reach"}},
  }},
}
local Wings = {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Wings"}},
  {Function = BBIf, Params = {Src1Var = "Wings", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSetSlotSpellCooldownTime, Params = {SrcValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2,
      OwnerVar = "Owner"}},
  }},
}}
BuffOnKillBuildingBlocks = {Wings}
BuffOnAssistBuildingBlocks = {Wings}
