-- NOT RETAIL. CharScriptHeimerdinger (1.0.0.132 character script) with the turret's health in the H-28G tooltip ("with @f2@ health") as Riot's
-- 1.0.0.151 replays send it: 260 at level 1, +15 per champion level, and +125 once Evolution Turret is rank 4 (replay 74...: 335, 350, 365, then
-- 490 at the rank-up, then 505, 520, 535). The wiki of 29/10/2012 says "260 + (15 x level)" and "rank 4: an additional 125 health"; the replays
-- start the level-1 figure at 260, so the replays are followed. The 132 script writes 260 for every level.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "HeroLevel" } },
    { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 15, MathOp = MO_MULTIPLY, DestVar = "TurretHealth" } },
    { Function = BBMath, Params = { Src1Var = "TurretHealth", Src1Value = 0, Src2Value = 245, MathOp = MO_ADD, DestVar = "TurretHealth" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "QRank" } },
    { Function = BBIf, Params = { Src1Var = "QRank", Value2 = 4, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "TurretHealth", Src1Value = 0, Src2Value = 125, MathOp = MO_ADD, DestVar = "TurretHealth" } },
    } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "TurretHealth", Index = 2, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    } },
}
