-- Darius, character script (1.0.0.150). NOT RETAIL: written by hand, the 150 client ships this script with its PreLoad only.
-- Hemorrhage: each basic attack that lands on a unit (not a structure) adds a stack of DariusHemo (5 s, up to 5); DariusHemoInternal
-- deals the bleed. Darius gains 5% movement speed per enemy champion that bleeds from him.
-- Bleed per stack over 5 s: 12/15/18/21/24/27/30/33/36 at levels 1/3/5/7/9/11/13/15/18, +30% bonus attack damage, magic damage: the
-- League of Legends wiki's Darius page as it stood on 17 October 2012 (WikiTeam's full-history dump of leagueoflegends.wikia.com,
-- archive.org item wiki-leagueoflegendswikiacom); the 150 data has no number for the passive.
SetVarsByLevelBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "HemoBase",
    SrcValueByLevel = { 12, 12, 15, 15, 18, 18, 21, 21, 24, 24, 27, 27, 30, 30, 33, 33, 33, 36 } } },
}
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DariusHemoMarker",
    BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1,
    StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
    BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1,
    StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers",
    BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1,
    StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
CharOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
          { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.3, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
          { Function = BBMath, Params = { Src1VarTable = "CharVars", Src1Var = "HemoBase", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0,
            MathOp = MO_ADD, DestVar = "PerStack" } },
          -- Four ticks per application in Riot's 150 replays (three 1.25 s apart and one at the end): a quarter of the stack's damage each.
          { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Value = 0.25, MathOp = MO_MULTIPLY,
            DestVarTable = "NextBuffVars", DestVar = "DamageAmount" } },
          -- Type: Riot sent the stacks of an attack as Poison (23: 1 486 of 1 487 adds) and those of Decimate as DamageOverTime (12: 2 281 of 2 282).
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DariusHemo",
            BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_Poison, Duration = 5.1, MaxStack = 5, NumberOfStacks = 1,
            StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
          -- Hidden: Riot's 1.0.0.150 server never sent DariusHemoInternal to a client (CN 1.0.0.1501 replay ac137bec, two Darius, 22 min).
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DariusHemoInternal",
            BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 5.1, MaxStack = 1, NumberOfStacks = 1,
            StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.03, IsHiddenOnClient = true } },
        } },
      } },
    } },
  } },
}
-- Apprehend roots Darius himself while he throws the axe: Riot's 1.0.0.150 server added Root (BUFF_Snare, 0.35 s, from Darius) to Darius
-- at each DariusAxeGrabCone cast, before the pull (38 casts of 38 in the CN 1.0.0.1501 replay ac137bec; 158 of 158 in the 1.0.0.151 ones).
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "Slot", Info = GetSpellSlot } },
  -- Noxian Guillotine turns Darius to his target at the cast: Riot sent a FaceDirection (150 0x4D) with every R cast answer (123 of 123,
  -- 1.0.0.1501/151 replays), as the shipped scripts that call BBFaceDirection at the cast (Infected Cleaver 457 of 457).
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBApplyRoot, Params = { AttackerVar = "Owner", TargetVar = "Owner", Duration = 0.35 } },
  } },
}
-- The 150 character script preloads dariusexecutecastsound.troy, but the client has no such particle file: it is not created.
-- Riot's server did send it at each R cast (17 of 17, CN 1.0.0.1501 replay; hash of "dariusexecutecastsound.troy"); the 150 client finds no
-- file for it and draws nothing, so leaving it out changes nothing on screen.
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Bleeding", SrcValue = 0 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 25000,
    Flags = "AffectEnemies AffectHeroes ", IteratorVar = "Unit", BuffNameFilter = "DariusHemo", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Unit", AttackerVar = "Owner", BuffName = "DariusHemo" }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "Bleeding", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "Bleeding" } },
    } },
  } },
  { Function = BBMath, Params = { Src1Var = "Bleeding", Src1Value = 0, Src2Value = 0.05, MathOp = MO_MULTIPLY, DestVar = "Haste" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Haste", Delta = 0 } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "dariushemo" } },
  { Function = BBPreloadSpell, Params = { Name = "dariushemointernal" } },
  { Function = BBPreloadSpell, Params = { Name = "dariushemovisual" } },
  { Function = BBPreloadParticle, Params = { Name = "dariusexecutecastsound.troy" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "dariushemomarker" } },
  { Function = BBPreloadSpell, Params = { Name = "dariushemospeedkuomanager" } },
  { Function = BBPreloadSpell, Params = { Name = "dariusrecalloverridebuff" } },
  { Function = BBPreloadSpell, Params = { Name = "dariusaxegrabarmorpen" } },
}
-- Tooltip numbers (the 150 client fills them from the script; read off Riot's 1.0.0.150/151 replays, SpellTooltipVariables of Darius's
-- own spellbook): Decimate (+@f2@) = 0.7 bonus attack damage (@f1@, 1.05, is not drawn by the text), Noxian Guillotine (+@f1@) = 0.75 bonus
-- attack damage (the ratio DariusExecute uses) and @f3@ = its maximum, (base + that) doubled by five stacks of Hemorrhage (Effect3 x 5).
-- Without these writes the client shows +0 whatever Darius owns.
UpdateSelfBuffActionsBuildingBlocks = {
  -- Honed Blade shows in his buff bar from the first pass after Apprehend is learnt, once per game (Riot's 1.0.0.150/151 replays: 16 adds, type
  -- Aura, 25000 s, 0.24 s after the rank).
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "ApprehendRank" } },
  { Function = BBIf, Params = { Src1Var = "ApprehendRank", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "DariusAxeGrabArmorPen" }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DariusAxeGrabArmorPen",
        BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1,
        StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 1.05, MathOp = MO_MULTIPLY, DestVar = "QFirst" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QFirst", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.7, MathOp = MO_MULTIPLY, DestVar = "QBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QBonus", Index = 2, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.75, MathOp = MO_MULTIPLY, DestVar = "RBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "RBonus", Index = 1, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBIf, Params = { Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "RBase", Effect = 1, SpellName = "DariusExecute", LevelVar = "RLevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "RStack", Effect = 3, SpellName = "DariusExecute", LevelVar = "RLevel" } },
    { Function = BBMath, Params = { Src1Var = "RStack", Src1Value = 0, Src2Value = 5, MathOp = MO_MULTIPLY, DestVar = "RMore" } },
    { Function = BBMath, Params = { Src1Var = "RMore", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "RMore" } },
    { Function = BBMath, Params = { Src1Var = "RMore", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "RFactor" } },
    { Function = BBMath, Params = { Src1Var = "RBase", Src1Value = 0, Src2Var = "RBonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "RTotal" } },
    { Function = BBMath, Params = { Src1Var = "RTotal", Src1Value = 0, Src2Var = "RFactor", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "RMax" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "RMax", Index = 3, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
