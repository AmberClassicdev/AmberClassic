-- NOT RETAIL. MonsterRegenSpell (1.0.0.132 script: the Healing Sigil of the small camps, cast on the killer by RegenerationRuneAura's
-- BuffOnDeath) with the mana of patches 1.0.0.135 and 1.0.0.138 (patch notes, General): "Small monster camp sigils now restore up to 30 Mana
-- in addition to Health" (135), then "Monster regeneration sigils now restore up to 40 mana, from 30" (138). The 1.0.0.150 tooltip of the
-- aura (game_buff_tooltip_RegenerationAura): "restores an increasing amount of Health and Mana to its killer, based on how much Health and
-- Mana are missing"; the 2012 wiki pages of Wraith and Giant Wolf: "gives back a percentage of missing health and mana".
-- The 132 health part is kept as is (60 x missing health fraction, at least 10). Reconstruction: the mana formula is not shipped; it is
-- written on the health part's model, 40 x the missing mana fraction (40 for an empty pool: "up to 40"), with no minimum because the notes
-- give none. BBIncPAR touches only a mana pool, so energy and manaless champions get nothing.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBGetPAROrHealth, Params = { DestVar = "manaPercent", OwnerVar = "Target", Function = GetPARPercent, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src2Var = "manaPercent", Src1Value = 1, Src2Value = 0, DestVar = "missingManaPercent", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src2Var = "missingManaPercent", Src1Value = 40, Src2Value = 0, DestVar = "manaToRestore", MathOp = MO_MULTIPLY } },
    { Function = BBIncPAR, Params = { TargetVar = "Target", PARType = PAR_MANA, Delta = 0, DeltaVar = "manaToRestore" } },
  } },
}
