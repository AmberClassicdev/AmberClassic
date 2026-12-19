-- NOT RETAIL. MordekaiserCOTGSelf (1.0.0.132 script: the buff on Mordekaiser while his ghost lives). The 1.0.0.150 client's file adds
-- SpellToggleSlot = 4 (the R slot drawn as toggled on while the buff runs, the slot that holds MordekaiserCotGGuide then; see
-- MordekaiserCOTGPetBuff2.lua). A toggled slot casts without mana (BbHookRouter.IsSpellToggledOn).
Patches = {
  { Global = "SpellToggleSlot", Value = 4, New = true },
}
