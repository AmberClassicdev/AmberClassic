-- Ziggs, Short Fuse: the fuse is ready (see CharScriptZiggs.lua). NOT RETAIL: written for Amberline.
-- While it lasts, Ziggs's basic attack is ZiggsPassiveAttack (Data*ExtraSpell2 of Ziggs: extra slot 1), as Darius's Crippling Strike
-- replaces his. The release's stub sets SpellToggleSlot 2 for this buff; it is cleared here, the fuse has no spell slot of its own.
SpellToggleSlot = nil
OnBuffActivateBuildingBlocks = {
  { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 1, CancelAttack = false,
      AutoAttackSpellLevel = 1 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
}
