-- NOT RETAIL. CharScriptOlaf (1.0.0.132 script). Its CharOnSpellCast gave Olaf the OlafAxeThrow buff (landing and facing points) when the Q slot
-- cast OlafAxeThrow. In 1.0.0.150 the slot is OlafAxeThrowCast, which gives that buff itself and fires OlafAxeThrow as an extra spell
-- (150/scripts/Spells/OlafAxeThrowCast.lua). That extra cast still raised this hook, whose GetCastSpellTargetPos has no spell to read there and
-- failed; the block is left out, the buff coming from OlafAxeThrowCast alone.
--
-- Tooltip (150 client, "+@f1@"): Undertow's figure is his bonus attack damage, what OlafAxeThrowDamage adds (Riot's 1.0.0.151 replays send it
-- in his Q slot: 3.5, 4.0, 4.5 ... 21.19). Nothing wrote it: the client showed +0.
Patches = {
  { Global = "CharOnSpellCastBuildingBlocks", Function = "BBIf", Where = { Src1Var = "SpellName", Value2 = "OlafAxeThrow" }, Blocks = {} },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
