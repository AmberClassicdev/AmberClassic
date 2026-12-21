-- NOT RETAIL. CharScriptTwitch (1.0.0.132 script: Deadly Venom). Riot's BuffAdd2 of DeadlyVenom carries 6.0 s (150/151 replays, 1 192 adds;
-- the 150 tooltip says "over 6 seconds"), where the 1.0.0.132 script adds it for 6.1 s.
--
-- Tooltips (150 client, "+@f1@"): CharScriptTwitch (1.0.0.132 character script) with Expunge's tooltip at 1.0.0.150: "(+@f1@)" per stack is 25% of his bonus attack
-- damage (the wiki of 10/11/2012 "+25% bonus AD"; Riot's 1.0.0.151 replays send the same figure in his E slot). The 132 script writes none.
Patches = {
  { Global = "CharOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "DeadlyVenom" }, Set = { Duration = 6 } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
    { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.25, MathOp = MO_MULTIPLY, DestVar = "StackBonus" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "StackBonus", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    } },
}
