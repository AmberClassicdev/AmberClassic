-- NOT RETAIL. BrandWildfireMissile, Pyroclasm (R) (1.0.0.132 script) with the 1.0.0.144 changes (patch notes 1.0.0.144, riftpatchnotes.com): "Missile speed no
-- longer increases when hitting ablaze targets" and "If Pyroclasm strikes an ablaze target, the next bounce will now prioritize champions".
-- The 132 script bounces from an ablaze target with slot 4 (ExtraSpell5, BrandWildfireMissile2: the faster chain); the 1.0.0.150 Brand data
-- has no ExtraSpell5 to 8, and every bounce goes as slot 1 (BrandWildfireMissile, 1000 speed in the 150 data). From an ablaze target, the
-- bounce first looks among enemy champions only (the same shipped loop with champions alone); its DoOnce stops the general loop once it fired.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellCast", Where = { SlotNumber = 4 }, Set = { SlotNumber = 1 }, Count = 2 },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBForEachUnitInTargetAreaRandom", Where = { Range = 600 },
    Blocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Attacker", BuffName = "BrandAblaze" },
        SubBlocks = { { Function = "Matched", Set = { Flags = "AffectEnemies AffectHeroes " } } } },
      { Function = "Matched" },
    } },
}
