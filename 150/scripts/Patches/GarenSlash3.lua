-- NOT RETAIL. GarenSlash3, Decisive Strike (Q) (1.0.0.132 script) with the 1.0.0.145 rework (patch notes 1.0.0.145, riftpatchnotes.com; the 150
-- tooltip): Garen "breaks free from all slows" on activation, and the 35% movement speed lasts 1.5/2.25/3/3.75/4.5 s by rank (132: 4 s). The
-- speed, cooldown (8 s), damage, silence and the 4.5 s window are BbScriptOverridesLine rows.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetSlotSpellCooldownTimeVer2", Where = { SlotNumber = 0 },
    Blocks = { { Function = "Matched" }, { Function = BBSpellBuffRemoveType, Params = { TargetVar = "Owner", Type = BUFF_Slow } } } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "GarenFastMove" },
    Set = { Duration = 0, DurationByLevel = { 1.5, 2.25, 3, 3.75, 4.5 } } },
}
