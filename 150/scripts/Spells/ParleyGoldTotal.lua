-- NOT RETAIL: a server-side helper (BUFF_Internal, never sent). A kill by Parley runs on the victim's buff, which cannot reach Gangplank's own
-- variables; this one stands on Gangplank for a moment, adds the gold (InstanceVars.Plunder) to his total and writes it as the second
-- variable of Parrrley's tooltip (Patches/Parley.lua).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Plunder", RequiredVarTable = "InstanceVars" } },
  { Function = BBMath, Params = { Src1Var = "GoldPlundered", Src1VarTable = "CharVars", Src2Var = "Plunder", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
    DestVar = "GoldPlundered", DestVarTable = "CharVars", MathOp = MO_ADD } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "GoldPlundered", ValueVarTable = "CharVars", Index = 2, SlotNumber = 0, SlotType = SpellSlots,
    SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
}
