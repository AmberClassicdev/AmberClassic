-- NOT RETAIL. CharScriptShaco (1.0.0.132 character script) with Two-Shiv Poison's tooltip at 1.0.0.150: "(+@f1@)" is his bonus attack damage,
-- the share the spell deals since 1.0.0.136 (Patches/TwoShivPoison.lua; Riot's 1.0.0.151 replays send 18.76, 19.26, 19.76 ... in his E slot,
-- the same steps as Yorick's bonus attack damage). The 132 script writes none: the client showed +0.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
