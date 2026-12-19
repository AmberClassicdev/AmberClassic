-- NOT RETAIL. CharScriptRyze (1.0.0.132 character script) at 1.0.0.150 (Ryze's patch history on the League of Legends wiki, V1.0.0.139):
--   Desperate Power: "Removed: Passive 75 / 150 / 225 bonus mana." The script gave Ryze 75 maximum mana at each rank of his ultimate
--   (CharOnLevelUpSpell, slot 3); that block goes.
--   Spell Flux: "New Effect: Has a 1% Mana ratio." Its 1.0.0.150 tooltip shows the mana part as @f1@ ("plus @Effect3Amount@% of Ryze's
--   maximum Mana (+@f1@)"), which the script fills for Overload and Rune Prison only: Spell Flux's (slot 2) is set the same way, 1%.
-- The tooltips' 6.5% and 4.5% are rows of BbScriptOverrides.Line150.OtoR.RyzeRammus.cs.
Patches = {
  { Global = "CharOnLevelUpSpellBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Slot", Value2 = 3 }, Blocks = {} },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSetSpellToolTipVar", Where = { ValueVar = "BonusDamage2" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBMath, Params = { Src1Var = "Mana", Src1Value = 0, Src2Value = 0.01, DestVar = "BonusDamage3", MathOp = MO_MULTIPLY } },
      { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusDamage3", Index = 1, SlotNumber = 2, SlotType = SpellSlots,
          SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    } },
}
