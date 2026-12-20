-- NOT RETAIL. XerathArcanopulseExtended (1.0.0.132 script). Riot's server names the extra slot before it casts from it: in the 1.0.0.151 replay 462aa71d (the
-- only one with Xerath; the 151 notes say nothing of him) a ChangeSlotSpellData of slot 43 (extra slot 1), "XerathArcanopulseDamageExtended", goes out with each Arcanopulse cast in Locus of Power (26 times).
-- The 1.0.0.132 script casts from the extra slot without naming it.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellCast", Where = { SlotType = ExtraSlots },
    Before = { { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "XerathArcanopulseDamageExtended",
      TargetVar = "Owner" } } } },
}
