-- NOT RETAIL. InfernalGuardian, Summon Tibbers (R) (1.0.0.132 script) with the 1.0.0.138 Pyromania change: "Spells that activate the stun no longer build a charge"
-- (patch notes 1.0.0.138, riftpatchnotes.com). The 132 script reads Pyromania_particle into Count, stuns and removes it when Count >= 1, then
-- always adds a Pyromania charge; the patch adds the charge only when no stun was spent (Count < 1). The charge count (5 -> 4, same notes) is a
-- BbScriptOverrides row on Pyromania.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Pyromania" },
    Blocks = { { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_LESS_THAN }, SubBlocks = { { Function = "Matched" } } } } },
}
