-- NOT RETAIL. Philosopher's Stone (1.0.0.132 script, which still runs on 1.0.0.150). The 1.0.0.150 tooltip adds a counter the 132 one lacks:
-- game_item_tooltip_3096 "Philosopher's Stone - Gold Earned: @f1@". The 132 script never sets it, so it stayed at 0. Riot's server sent it as the
-- item slot's first spellbook tooltip value, a whole number of gold that grows by 1 about every 2 s (the item's 5 gold per 10 s):
-- 1.0.0.150 replay 5f6e5c45 (Heart of Gold bought at 374.2 s, 540 values, 2 at 382.4 s, 520 at 1418.7 s) and 1.0.0.151 replay 462aa71d
-- (Heart of Gold, 368 values). Reconstruction: the count is the time since the item's PhilosophersStone window opened x 0.5, rounded down; Riot's
-- count runs 2 to 4 s behind that (when its clock started is not known).
-- The gold itself starts about 2 seconds after the purchase: in Riot's 1.0.0.150 replays (20 purchases of the four gold items) the first
-- half-second payment with the extra 0.25 gold comes 2.4 to 3.0 s after it. Reconstruction: the script's window opens at its first 2-second
-- turn and is renewed every 2 seconds instead of 9 (the client is never told of an Internal buff).
Patches = {
  { Global = "OnActivateBuildingBlocks", New = true, Value = {
    { Function = BBGetGameTime, Params = { SecondsVar = "GoldStart", SecondsVarTable = "InstanceVars" } },
    { Function = BBMath, Params = { Src1Var = "GoldStart", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 2, MathOp = MO_ADD, DestVar = "GoldStart", DestVarTable = "InstanceVars" } },
  } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBExecutePeriodically", Where = { TimeBetweenExecutions = 9 }, Set = { TimeBetweenExecutions = 2 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "GoldStart", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "GoldEarned" } },
    { Function = BBMath, Params = { Src1Var = "GoldEarned", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "GoldEarned" } },
    { Function = BBMath, Params = { Src1Var = "GoldEarned", Src1Value = 0, Src2Value = 0, MathOp = MO_ROUNDDOWN, DestVar = "GoldEarned" } },
    { Function = BBMath, Params = { Src1Var = "GoldEarned", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "GoldEarned" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "GoldEarned", Index = 1, SlotNumber = 0, SlotNumberVar = "Slot", SlotType = InventorySlots,
        SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Attacker" } },
  } },
}
