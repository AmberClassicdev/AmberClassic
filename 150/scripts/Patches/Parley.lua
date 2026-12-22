-- NOT RETAIL. Parley, Parrrley (Q) (1.0.0.132 script) with the 1.0.0.143 change "Now refunds half the mana cost if it kills the target" (patch
-- notes 1.0.0.143, riftpatchnotes.com; the 150 tooltip). Where the 132 buff gives the kill's extra gold, Gangplank also gets back half of
-- Parley's mana cost at his rank, read from the player's 150 spell data (ManaCost1-5).
-- The kill's gold is added to the "Total Gold Plundered" of the 150 tooltip (@f2@; ParleyGoldTotal.lua): Riot's server counted it from 0, by
-- 4 at rank 1, up to 545 in the 1.0.0.151 replays.
Patches = {
  { Global = "BuffOnDeathBuildingBlocks", Function = "BBIncGold", Where = { DeltaVar = "GoldGain" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBSetVarInTable, Params = { DestVar = "Plunder", DestVarTable = "NextBuffVars", SrcVar = "GoldGain", SrcVarTable = "InstanceVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ParleyGoldTotal", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.1, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "ManaCost", DataField = "ManaCost", DataFieldByLevel = true, SpellName = "Parley", LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "ManaCost", Src1Value = 0, Src2Value = 0.5, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBIncPAR, Params = { TargetVar = "Attacker", PARType = PAR_MANA, Delta = 0, DeltaVar = "Refund" } },
    } },
}
