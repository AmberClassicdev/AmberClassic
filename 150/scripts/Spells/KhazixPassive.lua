-- NOT RETAIL. Unseen Threat, 1.0.0.150 (Kha'Zix released in 1.0.0.148). While no enemy unit's team sees Kha'Zix he gains KhazixPDamage;
-- his next basic attack on an enemy champion spends it for bonus magic damage and a 2 s slow (KhazixPSlow).
-- Numbers: the slow is KhazixPassive Effect2 (35 in the 150 data; the 1.0.0.154 notes: "Slow reduced to 25% from 35%"). The damage is
-- "15-220" by level before 1.0.0.154 (same notes); the steps are LoL Wikia's, Kha'Zix, rev 1461317 (2012-11-12): 15/20/25/35/45/55/65/
-- 75/85 at levels 1-9, 95/110/125/140/155/170/185/200/220 at 10-18 (CharVars.UnseenThreatDamage, set by CharScriptKhazix), and its
-- "+ 50% AP" is the ratio (also the RiotZed public source's for 4.17).
-- Evolutions: once the server marks Q, W or E evolved, this buff puts KhazixQLong, KhazixWLong or KhazixELong in the slot (BBSetSpell keeps
-- the rank; the cooldown left is put back, since BBSetSpell clears it; the RiotZed public source swaps the same way). Evolved Q adds KhazixQ Effect5 to his attack range (150 tooltip). Evolved E
-- resets Leap's cooldown on a champion kill or assist (150 tooltip). Each evolved slot also gets its 150 buff (KhazixQEvo, KhazixWEvo,
-- KhazixEEvo, KhazixREvo: the icon and tooltip of the evolution, and for R the evolved camouflage's own effect); CharScriptKhazix preloads them.
-- Those buffs are BUFF_Aura (type 1), as Riot's 1.0.0.151 server sent them (19 of 19 adds, after the evolution's cast and voice): a
-- BUFF_Internal buff never reaches the client, and the evolution's icon never showed.
-- The Hunt is On!: once Kha'Zix and an enemy Rengar are both level 16 (contemporary player reports, September 2012; no 150 file gives the
-- moment), Kha'Zix gets KhazixHunt and Rengar KhazixHuntEnemy (KhazixHunt.lua says who wins what).
-- Isolated enemies near him are marked for his client (KhazixQAlone.lua).
-- What the client is shown at an evolution (the RiotZed public source's sequence from 4.17 traffic, with the 150 files' own names): the
-- clip that hides the evolved part stops (Hide_Claws, Hide_Spikes, Hide_Wings of the 150 animation file, overridden with NONE), W and E
-- take their _evo clips, the evolution's spell (KhazixQEvo ..., whose 150 record plays Evo2Q ...) is put in the free extra slot
-- (ExtraSpell5, empty in the 150 character file) and cast, and a ready Unseen Threat is added again so that its hands show the new pair.
-- Unseen Threat's hit draws khazix_p_tar.troy where the target stands (preloaded by the KhazixPDamage 150 file).
-- Riot's 1.0.0.151 server changed Kha'Zix's voice at each evolution (ChangeCharacterVoice, in the frame of the evolution's cast): "_evo_Q",
-- then "_evo_QW", "_evo_QWE", "_evo_QE", "_evo_QER", "_evo_QR" (19 evolutions in 7 games). Every game evolved Q first, so whether the letters
-- follow the slots or the order of the evolutions is not shown; they follow the slots here (a choice).
local Voice = {Function = BBIf, Params = {Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 0, DestVar = "Voice0"}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 1, DestVar = "Voice1"}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Voice2"}},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Voice3"}},
  {Function = BBIf, Params = {Src1Var = "Voice0", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Voice1", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBIf, Params = {Src1Var = "Voice2", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QWER"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QWE"}},
        }},
      }},
      {Function = BBElse, Params = {}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QWR"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QW"}},
        }},
      }},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBIf, Params = {Src1Var = "Voice2", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QER"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QE"}},
        }},
      }},
      {Function = BBElse, Params = {}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_QR"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_Q"}},
        }},
      }},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Voice1", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBIf, Params = {Src1Var = "Voice2", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_WER"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_WE"}},
        }},
      }},
      {Function = BBElse, Params = {}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_WR"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_W"}},
        }},
      }},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBIf, Params = {Src1Var = "Voice2", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_ER"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_E"}},
        }},
      }},
      {Function = BBElse, Params = {}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Voice3", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
          {Function = BBSetVoiceOverride, Params = {TargetVar = "Owner", OverrideSuffix = "_evo_R"}},
        }},
        {Function = BBElse, Params = {}, SubBlocks = {
        }},
      }},
    }},
  }},
}}
-- His run (Riot's 1.0.0.150 to 152 replays, two skins; CharScriptKhazix preloads no other buff that could hold it, and the shipped scripts have
-- nothing for it). At each pass, sent only when it changes:
-- - fast from 395 movement speed (never at 391.87 or below, always at 395): Run_fast; with a haste on him (a BUFF_Haste buff: Void Assault, Song of
--   Discord, Ghost) one step above what he had before it, whatever the speed is then: Run_fast from the plain run, Run_haste from the fast one;
-- - in a brush Run_in_brush at any speed;
-- - with Leap evolved Run_fly, Run_fast_fly and Run_haste_fly instead;
-- - during Void Assault's stealth neither the brush nor the wings count.
-- RunFast is the last step without a haste; RunAnim the clip last sent: 1 Run, 2 Run_fast, 3 Run_haste, 4 to 6 the same three _fly, 7 Run_in_brush.
local RunClip = {Function = BBIf, Params = {Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "Want", SrcValue = 1}},
  {Function = BBIfHasBuffOfType, Params = {TargetVar = "Owner", BuffType = BUFF_Haste}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "Want", SrcValue = 2}},
    {Function = BBIf, Params = {Src1Var = "RunFast", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Want", SrcValue = 3}},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "RunFast", DestVarTable = "InstanceVars", SrcValue = false}},
    {Function = BBGetStat, Params = {Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS"}},
    {Function = BBIf, Params = {Src1Var = "MS", Value2 = 395, CompareOp = CO_GREATER_THAN_OR_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "RunFast", DestVarTable = "InstanceVars", SrcValue = true}},
      {Function = BBSetVarInTable, Params = {DestVar = "Want", SrcValue = 2}},
    }},
  }},
  {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixRStealth"}, SubBlocks = {
    {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Wings"}},
    {Function = BBIf, Params = {Src1Var = "Wings", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBMath, Params = {Src1Var = "Want", Src1Value = 0, Src2Value = 3, DestVar = "Want", MathOp = MO_ADD}},
    }},
    {Function = BBIsInBrush, Params = {UnitVar = "Owner", ResultVar = "InBrush"}},
    {Function = BBIf, Params = {Src1Var = "InBrush", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Want", SrcValue = 7}},
    }},
  }},
  {Function = BBIf, Params = {Src1Var = "Want", Src2Var = "RunAnim", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcVar = "Want"}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Run", OwnerVar = "Owner"}},}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 2, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run_fast", OwnerVar = "Owner"}},}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 3, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run_haste", OwnerVar = "Owner"}},}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 4, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run_fly", OwnerVar = "Owner"}},}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 5, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run_fast_fly", OwnerVar = "Owner"}},}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 6, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run_haste_fly", OwnerVar = "Owner"}},}},
    {Function = BBIf, Params = {Src1Var = "Want", Value2 = 7, CompareOp = CO_EQUAL}, SubBlocks = {{Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run_in_brush", OwnerVar = "Owner"}},}},
  }},
}}
OnBuffActivateBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1}},
  {Function = BBSetVarInTable, Params = {DestVar = "RunFast", DestVarTable = "InstanceVars", SrcValue = false}},
}
BuffOnUpdateActionsBuildingBlocks = {
  RunClip,
  -- Unseen Threat's tooltip (Riot's replays, Kha'Zix's buff slot 2): @f1@ = the bonus damage by level (CharVars.UnseenThreatDamage), @f2@ = its 0.5 ability power, @f3@ = the slow, Effect2.
  {Function = BBSetBuffToolTipVar, Params = {Value = 0, ValueVar = "UnseenThreatDamage", ValueVarTable = "CharVars", Index = 1}},
  {Function = BBGetStat, Params = {Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "TipAP"}},
  {Function = BBMath, Params = {Src1Var = "TipAP", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "TipBonus"}},
  {Function = BBSetBuffToolTipVar, Params = {Value = 0, ValueVar = "TipBonus", Index = 2}},
  {Function = BBGetSpellEffect, Params = {DestVar = "TipSlow", Effect = 2, SpellName = "KhazixPassive"}},
  {Function = BBSetBuffToolTipVar, Params = {Value = 0, ValueVar = "TipSlow", Index = 3}},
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
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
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
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Hide_Claws", OverrideAnim = "NONE", OwnerVar = "Owner"}},
      {Function = BBSetSpell, Params = {SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixQEvo", TargetVar = "Owner"}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
        SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
        UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
      Voice,
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixQEvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 1, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixWEvo"}, SubBlocks = {
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell2", OverrideAnim = "Spell2_evo", OwnerVar = "Owner"}},
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Hide_Spikes", OverrideAnim = "NONE", OwnerVar = "Owner"}},
      {Function = BBSetSpell, Params = {SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixWEvo", TargetVar = "Owner"}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
        SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
        UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
      Voice,
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixWEvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 2, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixEEvo"}, SubBlocks = {
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Hide_Wings", OverrideAnim = "NONE", OwnerVar = "Owner"}},
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell3", OverrideAnim = "Spell3_evo", OwnerVar = "Owner"}},
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell3_landing", OverrideAnim = "Spell3_evo_landing", OwnerVar = "Owner"}},
      {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Spell3_standup", OverrideAnim = "spell3_evo_standup", OwnerVar = "Owner"}},
      {Function = BBSetSpell, Params = {SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixEEvo", TargetVar = "Owner"}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
        SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
        UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
      Voice,
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixEEvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
    }},
  }},
  {Function = BBIsSpellEvolved, Params = {TargetVar = "Owner", SpellSlot = 3, DestVar = "Evolved"}},
  {Function = BBIf, Params = {Src1Var = "Evolved", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "KhazixREvo"}, SubBlocks = {
      {Function = BBSetSpell, Params = {SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "KhazixREvo", TargetVar = "Owner"}},
      {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
        SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
        UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
      Voice,
      -- Riot's replays: the evolved cloak's glow on Kha'Zix, sent right after the evolution's voice.
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", PosVar = "Owner", EffectName = "Khazix_Stealth_Evolved.troy", Flags = 0,
        EffectIDVar = "Glow", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false}},
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixREvo", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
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
      {Function = BBSetVarInTable, Params = {DestVar = "Damage", SrcVar = "UnseenThreatDamage", SrcVarTable = "CharVars"}},
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0.5,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
      {Function = BBGetSpellEffect, Params = {DestVar = "SlowPercent", Effect = 2, SpellName = "KhazixPassive"}},
      {Function = BBMath, Params = {Src1Var = "SlowPercent", Src1Value = 0, Src2Value = -100, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars",
        MathOp = MO_DIVIDE}},
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KhazixPSlow", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      {Function = BBGetUnitPosition, Params = {UnitVar = "Target", PositionVar = "At"}},
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "At", EffectName = "khazix_p_tar.troy", Flags = 0, EffectIDVar = "Threat", TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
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
-- Unseen Threat's attack clip, as Riot's 1.0.0.151 server played it (6 spectator games, 114 times): Attack1 and Attack2 take
-- Attack1_Passive in the frame where Kha'Zix starts an attack on an enemy champion while Unseen Threat is ready, and the next attack he
-- starts, on any target, takes the clips back (113 of 113). None of his ~1 300 attacks on a minion or a monster played it, so the ready
-- buff alone does not change the clip (Discord report of 20 December 2026: "Basic attacks uses the crit animation").
BuffOnPreAttackBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "ThreatSwing", SrcValue = false}},
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM}, SubBlocks = {
      {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixPDamage"}, SubBlocks = {
        {Function = BBSetVarInTable, Params = {DestVar = "ThreatSwing", SrcValue = true}},
      }},
    }},
  }},
  {Function = BBIf, Params = {Src1Var = "ThreatSwing", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Attack1", OverrideAnim = "Attack1_Passive", OwnerVar = "Owner"}},
    {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Attack2", OverrideAnim = "Attack1_Passive", OwnerVar = "Owner"}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Attack1", OwnerVar = "Owner"}},
    {Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Attack2", OwnerVar = "Owner"}},
  }},
}
