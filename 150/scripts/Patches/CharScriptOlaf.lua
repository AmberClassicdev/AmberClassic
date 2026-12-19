-- NOT RETAIL. CharScriptOlaf (1.0.0.132 script). Its CharOnSpellCast gave Olaf the OlafAxeThrow buff (landing and facing points) when the Q slot
-- cast OlafAxeThrow. In 1.0.0.150 the slot is OlafAxeThrowCast, which gives that buff itself and fires OlafAxeThrow as an extra spell
-- (150/scripts/Spells/OlafAxeThrowCast.lua). That extra cast still raised this hook, whose GetCastSpellTargetPos has no spell to read there and
-- failed; the block is left out, the buff coming from OlafAxeThrowCast alone.
Patches = {
  { Global = "CharOnSpellCastBuildingBlocks", Function = "BBIf", Where = { Src1Var = "SpellName", Value2 = "OlafAxeThrow" }, Blocks = {} },
}
