-- NOT RETAIL. Parley, Parrrley (Q) (1.0.0.132 script) with the 1.0.0.143 change "Now refunds half the mana cost if it kills the target" (patch
-- notes 1.0.0.143, riftpatchnotes.com; the 150 tooltip). Where the 132 buff gives the kill's extra gold, Gangplank also gets back half of
-- Parley's mana cost at his rank, read from the player's 150 spell data (ManaCost1-5).
-- "Total Gold Plundered: @f2@" of the 150 tooltip is the sum of that extra gold (Riot's 1.0.0.151 replays: 187 steps of 4 to 8, the rank's
-- gold); the 132 script writes none and the client showed 0.
Patches = {
  { Global = "BuffOnDeathBuildingBlocks", Function = "BBIncGold", Where = { DeltaVar = "GoldGain" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "ManaCost", DataField = "ManaCost", DataFieldByLevel = true, SpellName = "Parley", LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "ManaCost", Src1Value = 0, Src2Value = 0.5, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBIncPAR, Params = { TargetVar = "Attacker", PARType = PAR_MANA, Delta = 0, DeltaVar = "Refund" } },
      { Function = BBMath, Params = { Src1Var = "ParleyGold", Src1VarTable = "CharVars", Src2Var = "GoldGain", Src2VarTable = "InstanceVars",
        Src1Value = 0, Src2Value = 0, DestVar = "ParleyGold", DestVarTable = "CharVars", MathOp = MO_ADD } },
      { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "ParleyGold", ValueVarTable = "CharVars", Index = 2, SlotNumber = 0,
        SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Attacker" } },
    } },
}
