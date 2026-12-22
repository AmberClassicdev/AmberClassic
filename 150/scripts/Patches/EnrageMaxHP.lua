-- NOT RETAIL. EnrageMaxHP (1.0.0.132 script: the maximum health Enrage gives Sion for a kill, summed in CharVars.HPGain). "Total Health gained:
-- +@f1@" of the 150 tooltip is that sum (Riot's 1.0.0.151 replays, his E slot: steps of 1, 1.5, 2, 2.5 and 3, the rank's health); the 132 script
-- writes none and the client showed +0.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "HPGain", ValueVarTable = "CharVars", Index = 1, SlotNumber = 2,
      SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
