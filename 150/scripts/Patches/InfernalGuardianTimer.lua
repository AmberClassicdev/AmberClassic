-- NOT RETAIL. InfernalGuardianTimer (1.0.0.132 script: the buff on Annie while Tibbers lives). The 1.0.0.150 client's file adds
-- SpellToggleSlot = 4 (the R slot drawn as toggled on while the buff runs, the slot that holds InfernalGuardianGuide then; see
-- InfernalGuardianBurning.lua, which also ends this buff when Tibbers goes).
Patches = {
  { Global = "SpellToggleSlot", Value = 4, New = true },
}
