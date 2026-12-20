-- NOT RETAIL. XerathArcanopulse (1.0.0.132 script). Riot's server names the extra slot before it casts from it: in the 1.0.0.151 replay 462aa71d (the
-- only one with Xerath; the 151 notes say nothing of him) a ChangeSlotSpellData of slot 42 (extra slot 0), "XerathArcanopulseDamage", goes out with each Arcanopulse (44 times).
-- The 1.0.0.132 script casts from the extra slot without naming it.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellCast", Where = { SlotType = ExtraSlots },
    Before = { { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "XerathArcanopulseDamage",
      TargetVar = "Owner" } } } },
}
