-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Duelist: the passive icon. CharScriptFiora renews the regeneration (FioraDuelistHot).

-- Tooltip numbers (the 150 client fills them from the script, they are not in the spell records): Lunge and Blade Waltz show
-- "(+@f1@)" = bonus attack damage x 0.6 and x 1.15, and this buff's text shows "@f1@" = the health one stack restores over 6 s
-- (7 + level, CharScriptFiora). All three read off Riot's 1.0.0.151 replays (787ad450, 8356812b: Duelist 8 at level 1 up to 20, Blade
-- Waltz's series is 1.9167 x Lunge's in every sample, so 1.15 against Lunge's 0.6). Blade Waltz's damage uses the same 1.15 (FioraDance.lua; the wiki's
-- patch history, FioraDance.lua): the tooltip follows Riot's, not that. Without these writes the client shows +0 whatever Fiora owns.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "QRatio", Coefficient = 1, SpellName = "FioraQ" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Var = "QRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "QBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QBonus", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 1.15, MathOp = MO_MULTIPLY, DestVar = "RBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "RBonus", Index = 1, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
  { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 7, MathOp = MO_ADD, DestVar = "PerStack" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "PerStack", Index = 1 } },
}
