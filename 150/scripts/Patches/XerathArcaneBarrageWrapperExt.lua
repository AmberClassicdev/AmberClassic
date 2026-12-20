-- NOT RETAIL. XerathArcaneBarrageWrapperExt (1.0.0.132 script). Riot's server names the extra slot before it casts from it: in the 1.0.0.151 replay 462aa71d (the
-- only one with Xerath; the 151 notes say nothing of him) a ChangeSlotSpellData of slot 44 (extra slot 2), "XerathArcaneBarrage", goes out with each Arcane Barrage (17 times).
-- The 1.0.0.132 script casts from the extra slot without naming it.
-- Choice: that replay has no Arcane Barrage cast in Locus of Power; this form casts the same spell from the same extra slot, so it names it too.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellCast", Where = { SlotType = ExtraSlots },
    Before = { { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "XerathArcaneBarrage",
      TargetVar = "Owner" } } } },
}
