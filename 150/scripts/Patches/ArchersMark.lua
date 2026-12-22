-- NOT RETAIL. ArchersMark (1.0.0.132 script: Hawkshot's passive, 1 to 5 gold per kill). "Total Gold Retrieved: @f1@ gold" of the 150 tooltip is
-- the sum of that gold (Riot's 1.0.0.150/151 replays, Ashe's E slot: 1, 2, 3 ..., each step the rank's gold); the 132 script writes none and the
-- client showed 0.
Patches = {
  { Global = "BuffOnKillBuildingBlocks", Append = {
    { Function = BBGetSpellEffect, Params = { DestVar = "KillGold", SpellName = "AsheSpiritOfTheHawk", Effect = 1, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "HawkGold", Src1VarTable = "CharVars", Src2Var = "KillGold", Src1Value = 0, Src2Value = 0,
      DestVar = "HawkGold", DestVarTable = "CharVars", MathOp = MO_ADD } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "HawkGold", ValueVarTable = "CharVars", Index = 1, SlotNumber = 2,
      SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
